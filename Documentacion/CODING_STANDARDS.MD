# Coding Standards

## General Rules

- Coding comments are written in SPANISH.
- Everything else: variables, constants, enums... is written in standard self-descriptive ENGLISH.
- Maximum line length: 100 characters
- Use 2 spaces for identation, not tabs
- Always use semicolons
- No unused variables

## Naming Conventions

- Variables: camelCase
- Functions: camelCase
- Classes: PascalCase
- Constants: SCREAMING_SNAKE_CASE
- Private properties: prefix with underscore `_privateProperty`
- Boolean variables: prefix with `is`, `has`, `should`, `can` (e.g., `isLoading`, `canRun`, `hasName`)

## Frontend

- Use TypeScript strict mode always
- No `any` types unless absolutely necessary and documented why
- Prefer `const` over `let`, never use `var`
- Use single quotes for strings, except when the string contains a single quote