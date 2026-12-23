# Data model: SvelteKit 3 upgrade

This feature stores nothing new and changes no stored data. There is no database migration.

These cookies must survive the upgrade and a rollback unchanged (FR-002). Their names, values and attributes stay the
same.

| Cookie | Holds | Set in |
|---|---|---|
| `itk_session` | the session token | `lib/server/api.ts` |
| `itk_pending` | the token between password and code, on `/sign-in` only | `lib/server/api.ts` |
| `itk_invite` | the invite during sign-up | `routes/account/sign-up/+page.server.ts` |
| `itk_lang` | `en` or `nl` | `routes/language/+page.server.ts` |
| `itk_theme` | `light` or `dark` | `lib/theme.ts` |

`page.state` (the open history card, the "show all" choice, a notice for the next page) lives in the browser's history
entry. Its shape in `app.d.ts` does not change.

`App.Error` gets a required `status` from the framework. The app's own fields (`message`, `kind`, `email`) stay.
