# License notes

Chodiag is currently prepared for private/beta use.

Third-party packages are summarized in `THIRD_PARTY_NOTICES.md`.

Important notes for future public GitHub releases:

- Keep notices for MPL-2.0, MIT and Apache-2.0 dependencies.
- Chodiag no longer includes third-party disk-health command line binaries.
- Chodiag does not execute external disk-health tools, installers or services.
- `assets/soundtrack.mp3`, if present, is user-provided / externally generated music. Chodiag only attempts to play it locally. It does not download music, generate music or need it for diagnostics.
- For a public release, remove `assets/soundtrack.mp3` unless redistribution rights are clear.
- If a signed public release is planned, use a proper code-signing certificate instead of SmartScreen bypasses.
- Do not include private diagnostic reports, logs, minidumps or customer data in the repository.
