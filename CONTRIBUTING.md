# Contributing

Thanks for helping improve PhoneBox Now Playing!

## Before changing code

- Search existing issues for a matching bug or idea. Open an issue for larger features before implementing them.
- Keep each pull request focused. Describe the user-visible change, the tested PhoneBox version, and any effects on existing installations.
- Use synthetic titles and artwork in tests, screenshots and issues. Do not include personal film profiles, account information, PhoneBox pairings or tokens.

## Local development

On Windows, run:

```powershell
.\Build.ps1 -Test
```

The script compiles the helper with the .NET Framework compiler and runs C# tests for artwork handling, editor persistence, cropping, and window behavior. With Node.js installed, it also runs the widget's JavaScript tests.

For HTML and CSS changes, test the widget in a large and a compact landscape layout. Keep support for Chromium 80-era Android WebViews: use explicit top/right/bottom/left positioning, avoid flex gap, newer JavaScript syntax, and container query units. PhoneBox itself may have size limitations on older WebViews.

For changes to installation, test against a separate PhoneBox agent profile and port. Use `-WhatIf` to preview a configuration change. Config writes need the agent's version header; avoid replacing unrelated settings or removing anything not owned by this add-on.

## Privacy and integration

The project reads and sends media data through the user's local PhoneBox agent. Keep that boundary, keep secret values out of the phone widget, and avoid additional network services. If you want to propose a change to the main PhoneBox project, follow [its contribution guidelines](https://github.com/ersinkoc/phonebox/blob/main/CONTRIBUTING.md).

## Submitting a PR

- Include a regression test when applicable.
- Update the relevant README or integration guide if behavior changes.
- Show screenshots for visual changes and describe how to reproduce the result.
- Make sure the GitHub Actions build and tests pass.

By contributing, you agree that your contributions are licensed under the project's [MIT license](LICENSE).
