# Frontend

Angular 22 standalone SPA. Use Node 22.22.3 as pinned in `.nvmrc` and npm 10.9.3 or later. `npm ci` installs the lockfile versions.

`npm start` serves the app at `http://localhost:4200` and proxies `/api/*` to the local ASP.NET Core API at `http://localhost:5047`. The Development build includes an unauthenticated shell preview and clearly marked empty feature placeholders; production builds replace the environment and omit private preview routes. No authentication, authorization or business data is implemented here.

Run `npm test` for Vitest unit tests and `npm run build` for the optimized production bundle. See the root README for the whole-repository setup and CI checks.
