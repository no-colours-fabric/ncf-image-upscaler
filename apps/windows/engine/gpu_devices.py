"""DXGI enumeration in DirectML device_id order. No serials/LUIDs are exported."""

import ctypes as c
import json
import uuid
import winreg


class Desc(c.Structure):
    _fields_ = [
        ("name", c.c_wchar * 128),
        ("vendor", c.c_uint),
        ("device", c.c_uint),
        ("subsystem", c.c_uint),
        ("revision", c.c_uint),
        ("dedicated", c.c_size_t),
        ("dedicated_system", c.c_size_t),
        ("shared", c.c_size_t),
        ("luid_low", c.c_uint),
        ("luid_high", c.c_int),
        ("flags", c.c_uint),
    ]


class Memory(c.Structure):
    _fields_ = [
        ("budget", c.c_ulonglong),
        ("current_usage", c.c_ulonglong),
        ("available_for_reservation", c.c_ulonglong),
        ("current_reservation", c.c_ulonglong),
    ]


def guid(value):
    return (c.c_ubyte * 16).from_buffer_copy(uuid.UUID(value).bytes_le)


def method(pointer, index, result, *args):
    table = c.cast(pointer, c.POINTER(c.POINTER(c.c_void_p))).contents
    return c.WINFUNCTYPE(result, c.c_void_p, *args)(table[index])


def release(pointer):
    if pointer:
        method(pointer, 2, c.c_ulong)(pointer)


def factory():
    iid = guid("770aae78-f26f-4dba-a829-253c83d1b387")
    value = c.c_void_p()
    call = c.WinDLL("dxgi").CreateDXGIFactory1
    call.argtypes = [c.c_void_p, c.POINTER(c.c_void_p)]
    call.restype = c.c_long
    if call(c.byref(iid), c.byref(value)) < 0:
        raise RuntimeError("DXGI factory unavailable")
    return value


def adapter(f, index):
    value = c.c_void_p()
    code = method(f, 12, c.c_long, c.c_uint, c.POINTER(c.c_void_p))(f, index, c.byref(value))
    if code < 0:
        return None
    return value


def inventory():
    f = factory()
    rows = []
    try:
        for index in range(32):
            a = adapter(f, index)
            if not a:
                break
            try:
                d = Desc()
                if method(a, 10, c.c_long, c.POINTER(Desc))(a, c.byref(d)) >= 0:
                    rows.append(
                        dict(
                            device_id=index,
                            device_name=d.name,
                            vendor_id=d.vendor,
                            hardware_id=d.device,
                            dedicated_bytes=d.dedicated,
                            shared_bytes=d.shared,
                            adapter_flags=d.flags,
                            software=bool(d.flags & 2),
                        )
                    )
            finally:
                release(a)
    finally:
        release(f)
    drivers = []
    try:
        with winreg.OpenKey(
            winreg.HKEY_LOCAL_MACHINE,
            r"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}",
        ) as key:
            for index in range(winreg.QueryInfoKey(key)[0]):
                name = winreg.EnumKey(key, index)
                if len(name) == 4 and name.isdigit():
                    try:
                        with winreg.OpenKey(key, name) as item:
                            drivers.append(
                                dict(
                                    device_name=str(winreg.QueryValueEx(item, "DriverDesc")[0]),
                                    driver_version=str(
                                        winreg.QueryValueEx(item, "DriverVersion")[0]
                                    ),
                                )
                            )
                    except OSError:
                        pass
    except OSError:
        pass
    return dict(
        adapters=rows,
        drivers=drivers,
        adapter_order="DXGI EnumAdapters1; not WMI or high-performance preference order",
    )


def video_memory(index):
    f = None
    a = None
    modern = c.c_void_p()
    try:
        f = factory()
        a = adapter(f, index)
        if not a:
            return dict(available=False)
        iid = guid("645967a4-1392-4310-a798-8053ce3e93fd")
        if (
            method(a, 0, c.c_long, c.c_void_p, c.POINTER(c.c_void_p))(
                a, c.byref(iid), c.byref(modern)
            )
            < 0
        ):
            return dict(available=False)
        result = {}
        for segment, label in [(0, "local"), (1, "nonlocal")]:
            data = Memory()
            code = method(modern, 14, c.c_long, c.c_uint, c.c_int, c.POINTER(Memory))(
                modern, 0, segment, c.byref(data)
            )
            if code >= 0:
                result[label] = {name: int(getattr(data, name)) for name, _ in Memory._fields_}
        return result or dict(available=False)
    except Exception:
        return dict(available=False)
    finally:
        release(modern)
        release(a)
        release(f)


if __name__ == "__main__":
    try:
        print(json.dumps(inventory(), ensure_ascii=True))
    except Exception as error:
        print(json.dumps(dict(adapters=[], drivers=[], error_type=type(error).__name__)))
