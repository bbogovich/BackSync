# Architecture

| Project | Target | Realizes | Holds |
|---|---|---|---|
| `src/BackSync.Core` | `net10.0` | A-CORE-1, A-SCAN-1, A-COPY-1 | [the engine](engine.md): scan, plan, copy |
| `src/BackSync.Presentation` | `net10.0` | A-UI-1 | [the state and the texts](app.md) of the interface, without any reference to it |
| `src/BackSync.Windows` | `net10.0-windows` | A-WIN-1 | calls to Windows; so far only the single running instance |
| `src/BackSync` | `net10.0-windows`, WPF | A-UI-1 | [the window, the dialog and the icon](app.md) |
| `tests/BackSync.Core.Tests` | `net10.0` | | the engine, on places in memory and on temporary folders |
| `tests/BackSync.Presentation.Tests` | `net10.0` | | the states of the window, and the words used |

```mermaid
flowchart LR
  App[BackSync] --> Presentation[BackSync.Presentation]
  App --> Windows[BackSync.Windows]
  App --> Core[BackSync.Core]
  Presentation --> Core
  Windows --> Core
```

The specification puts the interface in one element, A-UI-1. In the code it is two projects, so that everything except
the drawing of the window is tested without Windows.
