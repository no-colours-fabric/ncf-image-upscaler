# Window-center assertion investigation

Windows CI run 48033217091, job 147363281512, head
704461f7008113c48c4c252d5eb60c2653573aee failed the original
`Actual WPF window centered within monitor work area` assertion on a
1024 x 728 physical-pixel work area. Earlier build, isolation, lifecycle,
appearance and startup checks passed. No blind rerun or test skip was used.

Relevant original CI output:

```text
PASS Absent setting uses existing default
PASS Reading default never writes settings
PASS Fit inside work area, including negative coordinates 2
PASS Proportional shrink 3
PASS Centered in work area 4
PASS Never enlarge saved window 5
PASS Fit inside work area, including negative coordinates 6
PASS Proportional shrink 7
PASS Centered in work area 8
PASS Never enlarge saved window 9
PASS Fit inside work area, including negative coordinates 10
PASS Proportional shrink 11
PASS Centered in work area 12
PASS Never enlarge saved window 13
PASS Fit inside work area, including negative coordinates 14
PASS Proportional shrink 15
PASS Centered in work area 16
PASS Never enlarge saved window 17
PASS Fit inside work area, including negative coordinates 18
PASS Proportional shrink 19
PASS Centered in work area 20
PASS Never enlarge saved window 21
PASS Fit inside work area, including negative coordinates 22
PASS Proportional shrink 23
PASS Centered in work area 24
PASS Never enlarge saved window 25
PASS Fit inside work area, including negative coordinates 26
PASS Proportional shrink 27
PASS Centered in work area 28
PASS Never enlarge saved window 29
PASS Fit inside work area, including negative coordinates 30
PASS Proportional shrink 31
PASS Centered in work area 32
PASS Never enlarge saved window 33
PASS Fit inside work area, including negative coordinates 34
PASS Proportional shrink 35
PASS Centered in work area 36
PASS Never enlarge saved window 37
PASS Size persisted to disk
PASS Nonfinite size cannot replace valid preference
PASS Corrupt preference falls back safely
PASS Valid preference atomically repairs corrupt file
PASS No partial preference left
PASS New windows start normal rather than restoring maximize state
PASS Opening does not overwrite saved dimensions
PASS Actual HWND monitor queried
System.Exception: Actual WPF window centered within monitor work area
   at WindowSizeRegression.Check(Boolean value, String name)
   at WindowSizeRegression.Main(String[] args)
```

The original test required less than 0.01 DIP discrepancy between the requested
logical position and the realized window size. A local fractional preference
1180.37 x 690.21 reproduced that failure without changing the display or product
code. At 250% scaling, requested logical origin was (177.815, 66.895), realized
size 1180.4 x 690.4 DIP, and actual Win32 bounds (445,167)-(3396,1893) within
work area (0,0)-(3840,2060). Physical centers differ by only 0.5 pixel in X and
zero in Y. This is native integer-pixel realization, not an offscreen window.

The test now retains strict mathematical geometry/proportion checks, adds an
explicit physical bounds-within-work-area assertion, and checks realized HWND
centering within one physical pixel (independently rounded origin and extent).
It also keeps a fractional saved preference to exercise this case locally.
All 56 targeted window checks pass locally, including cancelled close,
normal/maximized persistence and proportionally reduced oversized square.
Production window code is unchanged by this test correction. Independent CI
for the new head remains required. This is controlled HWND/WPF evidence,
not native mouse input or a claim about every monitor configuration.
