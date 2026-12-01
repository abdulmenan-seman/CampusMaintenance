# FixmycampusClient

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 21.2.7.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to `http://localhost:4200/`. The application will automatically reload whenever you modify any of the source files.

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Authentication and role routing

The web client uses the cookie endpoints under `/api/auth/cookie`. Access and
rotating refresh tokens are stored by the API in `HttpOnly` cookies; they are not exposed to JavaScript. The client keeps
only the short-lived antiforgery request token in memory and sends it in the
`X-XSRF-TOKEN` header for unsafe requests. The existing JSON-token endpoints
remain available for non-browser clients.

The local API URL defaults to `http://localhost:5117/api` (the HTTP Development
profile). To use the HTTPS profile instead, set it to `https://localhost:7137/api`.
To override it,
define this before Angular's application bundle in `src/index.html`:

```html
<script>
  window.fixMyCampusConfig = { apiBaseUrl: 'https://your-api-host/api' };
</script>
```

The API must allow the exact client origin through `Cors:AllowedOrigins`. The
development configuration already allows `http://localhost:4200` and
`https://localhost:4200`. Local HTTP Development uses non-Secure `SameSite=Lax`
cookies so the local browser can use the HTTP launch profile. Development over
HTTPS and all non-Development environments use `Secure` cookies and
`SameSite=None`. In production, set
`Cors__AllowedOrigins__0` (and additional indexed values if needed) to the
deployed HTTPS origin(s). Wildcard origins are incompatible with credentialed
requests. The API and frontend must use HTTPS in production.

The temporary role-routing sample is available at `/auth/role-demo`. Its
`/system-admin`, `/central-admin`, `/campus-admin`, `/technician`, `/staff`,
and `/student` child routes use the same role guard as feature routes and check
the roles returned by the API; they do not simulate roles. Remove
`features/auth/testing/role-routing-demo.routes.ts` after role-specific
dashboards replace the sample.

### SystemAdmin portal

The SystemAdmin-only portal is available at `/system-admin/dashboard` and
`/system-admin/users`. Its standalone feature folders are organized as:

```text
src/app/
  core/auth/                         # Session, cookie/CSRF handling and guards
  features/system-admin/layout/      # Responsive header, account menu and sidebar
  features/system-admin/pages/       # SystemAdmin overview
  features/user-management/data-access/
  features/user-management/models/
  features/user-management/pages/   # User directory and account detail
```

User management consumes the existing `GET/POST /api/users`,
`GET /api/users/{id}`, `PATCH /api/users/{id}/status`, and role
assignment/removal endpoints. Directory
search and role filtering apply to the currently loaded server-paginated page;
the API remains the authority for permissions, account status rules, and role
assignment constraints. The create-user form intentionally excludes
`SystemAdmin`, matching the API's policy.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
