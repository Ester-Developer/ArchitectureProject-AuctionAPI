Tech stack
- Angular (modern LTS) with PrimeNG UI components and Sass for styling
- .NET Core (LTS) backend using Entity Framework Core for relational models and AWS DynamoDB for selected high-throughput/denormalized tables

UI style
- Design intent: modern, minimalist, high-end look
- Primary palette: luxury yellow as accent (use a single, consistent hex token for primary accent)
- Use ample whitespace, restrained typography, and high-contrast text on muted surfaces
- Component emphasis: clean cards, subtle shadows, consistent border radii, restrained animations

Naming conventions
- Frontend
  - Filenames: kebab-case (e.g., `user-profile.component.ts`)
  - Component classes, directives, pipes: PascalCase (e.g., `UserProfileComponent`)
  - Selectors: app-[feature] (e.g., `app-user-profile`)
  - Services: service suffix and camelCase filenames (e.g., `user.service.ts`, `UserService`)
  - Styles: use BEM-like classes for component-scoped styles; variables and mixins in `_variables.sass`
- Backend
  - C# types: PascalCase for classes, interfaces prefixed with `I` (e.g., `IUserRepository`)
  - Methods: PascalCase (e.g., `GetByIdAsync`)
  - Private fields: underscore + camelCase (e.g., `_logger`)
  - DTOs: suffix `Dto` (e.g., `UserDto`), domain entities no suffix
  - Repositories/Services: suffix `Repository` / `Service` on interfaces and implementations

Versioning & config
- Place runtime configuration in `appsettings.{Environment}.json` and use DI to bind typed configuration objects
- Surface API versioning via URL (e.g., `/api/v1/...`) or header consistently across the project

Notes
- Keep this file as the single source for stack, visual direction, and high-level naming conventions; implementation details belong in domain files.
