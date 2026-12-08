# SKILLS.md — Code Quality Rules for woTracker

This document defines the coding standards and conventions for **woTracker**, an
offline-first workout tracking PWA. Follow these rules when adding or changing code so
the codebase stays consistent. Rules are derived from the existing code — when in
doubt, match the surrounding files.

## Tech Stack (do not deviate without a reason)

- **React 19** with the **React Compiler** enabled (`babel-plugin-react-compiler`).
- **TypeScript** in `strict` mode, bundler module resolution, `verbatimModuleSyntax`.
- **Vite 7** for dev/build, **vite-plugin-pwa** for offline support.
- **TanStack Router** with **file-based routing** (`src/routes/`, `routeTree.gen.ts`).
- **Mantine v9** (`@mantine/core`, `@mantine/hooks`, `@mantine/dates`) for UI
  components, **Tailwind CSS v4** for layout/spacing utilities.
- **Dexie 4** (IndexedDB) with **dexie-react-hooks** for all persistence.
- **TanStack Query** for data from the API (account, later sync) only. Workout data is
  local and stays in Dexie.
- **@tabler/icons-react** for icons.
- **react-hook-form** for forms with validation (`useForm`, `useFieldArray`). Put
  rules in a shared hook (see `useWorkoutTemplateForm`), not hand-rolled state.
  Don't rely on `useFieldArray` `rules` — with StrictMode + the React Compiler
  they are skipped in development; check array-level rules in the submit handler
  with `setError` instead.

Do not introduce a competing library (another router, state manager, data layer, or UI
kit) for something the stack above already handles.

## TypeScript

- Keep `strict` on. Never add `// @ts-ignore` or `any` to silence an error — fix the
  type. `noUnusedLocals` and `noUnusedParameters` are enforced, so remove dead
  variables and imports.
- Define data shapes as exported `interface` declarations in `src/store/db.ts`. Reuse
  those interfaces everywhere instead of re-declaring object shapes.
- Type component props with a local `interface Props { ... }` and destructure them in
  the function signature.
- Use **type-only imports** for types (`import { type SessionExercise }` or
  `import type { WorkoutSession }`) — `verbatimModuleSyntax` requires it.
- Prefer `as const` tuples for fixed option sets (e.g. the `useToggle(["default",
  "edit"] as const)` session-mode pattern) so the values stay literal-typed.

## Components

- Write **function components**, never class components.
- Use **named exports** for reusable components (`export function ExerciseEditor(...)`);
  do not add `default` exports.
- Group components by feature under `src/components/`: `workoutTemplate/`
  (template cards, list, form/page skeletons), `workoutSession/` (session
  editing and history), `exercise/` (library picker, custom exercise form),
  `stats/`, `backup/`, `account/` (sign-in), `dev/`, and `shared/` for app-wide building blocks
  (`PageLayout`, `TextSkeleton`). Put a feature's skeleton next to the component
  it mirrors. Don't add files directly to `src/components/`.
- One component per file; name the file after the component (`TemplateCard.tsx`).
  Delete components once nothing imports them — don't leave dead files behind.
- Keep presentational components (`src/components/`) free of direct DB mutation logic —
  pass data in via props and surface user actions through `on*`/`onDelete*` callback
  props; the route passes those on to handlers from hooks.
- **Keep logic in custom hooks; routes only wire them to the UI.** Route
  components read params, call hooks and render; event handlers, async flows,
  DB calls and the state those flows need (e.g. a confirmation's open flag and
  a "deleting" flag) belong in a hook under `src/hooks/`, which returns
  ready-to-use handlers. When a handler ends with a page-specific step (close
  a modal, append to a form), take it as a callback option instead of leaving
  the handler in the route, so the hook can be reused. Examples:
  - `useWorkoutSession(sessionId)` owns session deletion: confirmation state,
    `deleting`, and `confirmDelete` (deletes, then goes back).
  - `useExercise({ sessionId, onAdded: close })` returns
    `handleSelectExercise`, and `useCustomExercises({ onCreated:
    handleSelectExercise })` returns `handleCreateCustomExercise`, which saves
    the custom exercise and then hands it on. Chaining callbacks like this
    keeps "create, then add" in one code path.

  Deletes inside a page (sets, exercises) don't ask for confirmation; the
  deleting hook keeps a copy of what it removes and passes an `UndoAction`
  (`message` + `undo`, which puts the same rows back) to an `onDeleted`
  callback. The route wires it to `useUndo().offerUndo` and renders
  `UndoNotifications`: one entry per delete, each with its own timer, so
  several deletes in a row can each be undone. Deleting a whole record
  (session, template) asks for confirmation instead.

  **Don't reach for `useEffect` to react to your own state changes.** If
  something should happen because the user did something (focus an input,
  reset a field, save), do it in that event handler or in a callback ref —
  not in an effect that watches the state the handler set. Derive values
  during render instead of syncing them into state with an effect. Effects
  are only for syncing with outside systems (timers, subscriptions, browser
  APIs). Example: to focus a set's weight input when it's unlocked, pass a
  module-level callback ref (`ref={disabled ? undefined : focusOnAttach}`);
  React calls it when the input becomes the active one, and its stable
  identity means re-renders don't refocus.

  Small UI-only state that no other page needs (e.g. which set row is being
  edited) can stay in the component.
- Event handlers are named `on<Thing>` or `handle<Thing>` (`onEditExercise`,
  `handleSubmit`). Keep that convention.
- While live queries are `undefined`, render a **skeleton shaped like the real
  content** (no spinners or "Loading..." text) so nothing shifts when the data
  arrives. Bail early with a page skeleton (`if (!session || !exerciseLogs)
  return <PageLayout><SessionSkeleton /></PageLayout>`; omitting `title` shows a
  bar placeholder), or keep data-independent UI (tabs, search) rendered and only
  replace the data part. Use `TextSkeleton` for text lines (it matches the line
  height) and size block skeletons to the real control (36px inputs/buttons).
  Wait for anything that adds lines (e.g. previous-performance hints) before
  leaving the skeleton, so it can't pop in afterwards.

## Data & Persistence (Dexie)

- **API endpoints live in `src/api/`, one file per area** (`auth.ts`): a `queryOptions`
  object plus a `use…Query` hook for each read, a `use…` mutation hook for each write
  (cache updates in its `onSuccess`). Components and hooks use those, never
  `fetch` or `apiGet`/`apiPost` directly. `client.ts` calls `VITE_API_URL` + the route (the
  API's own subdomain when deployed, `https://localhost:7258` locally, set in `.env`), sends the
  session cookie, adds the CSRF header and throws `ApiError` with the status;
  `queryClient.ts` holds the app-wide defaults (no retry on 4xx, mutations fail at once
  when offline).
- **All reads and writes go through `db` from `src/store/db.ts`.** Do not touch
  IndexedDB or `localStorage` directly. The one exception is the UI language
  (`src/i18n/translations.ts`), which must be read synchronously before the
  first render.
- Read reactive data with **`useLiveQuery`** so the UI updates automatically. Pass a
  correct dependency array (e.g. `[sessionId]`) just like React hooks.
- Every DB operation is **`async`/`await`**. Mutation helpers return the new record id
  when callers need it.
- **Ids are string UUIDs created on the device**: every new row gets
  `id: newId()` (`src/utils/ids.ts`) — never an auto-increment key, so rows
  made offline on different devices can't collide. Ids don't sort by creation
  time: order lists explicitly (`sortBy("order")`, by date or `createdAt`),
  never by relying on primary-key order.
- Group **multi-table writes in a `db.transaction("rw", ...)`** (see
  `workout/new.tsx`) so related rows commit atomically.
- Put mutation logic in **custom hooks** under `src/hooks/` (`useExercise`,
  `useExerciseLogEditor`) rather than inlining DB calls in components. Hooks use
  the same feature folders as components (`hooks/workoutTemplate/`,
  `hooks/workoutSession/`, `hooks/exercise/`, `hooks/backup/`, `hooks/account/`, `hooks/shared/`),
  plus `hooks/home/` for the home page's combined overview query.
- When updating the schema, add a **new `db.version(n).stores({...})`** migration — do
  not edit an existing version block.
- Exercises are either **strength** (sets of weight × reps in `sessionSets`) or
  **cardio** (`durationMinutes`/`distanceKm` on the `SessionExercise`, no sets). The
  `kind` field is optional on stored rows (older data has none), so always read
  it through **`exerciseKindOf(...)`** rather than `exercise.kind`, and copy it
  along when an exercise moves from library → template → session.
- Preserve ordering with the **sparse `order` field** convention (new items get
  `existing.length * 1000`) so rows can be reordered later without renumbering.

## Routing

- Add pages as files in `src/routes/`; the route tree is **generated** —
  `src/routeTree.gen.ts` is build output, so never edit it by hand.
- Each route file exports `Route = createFileRoute("/path")({ component })`.
- Route components are **code-split automatically** (`autoCodeSplitting` in
  `vite.config.ts`); keep heavy, page-specific imports inside the route (or a
  component it uses) so they stay out of the home page's bundle.
- `index.html` holds only the theme (dark background, `color-scheme`, Mantine's
  color-scheme attribute) so nothing flashes white before the JS loads — no
  markup; all structure is rendered by React.
- Read URL params via `Route.useParams()`; id params are the row ids as they are
  (string UUIDs), so use them in queries directly.
- Navigate with the typed `Link` component or `useNavigate()`; pass ids as `params`
  directly. Do not hand-build URL strings.

## Styling

- Use **Mantine components** for interactive UI (`Button`, `Card`, `Modal`,
  `NumberInput`, `ActionIcon`, `Title`, `Stack`, etc.) — don't hand-roll raw HTML
  equivalents.
- Mantine CSS is imported **per component** in `src/mantineStyles.ts`, not via
  `@mantine/core/styles.css`. When you use a Mantine component for the first
  time, add its `@mantine/core/styles/<Component>.css` there (plus any
  building-block components it needs), or it renders unstyled.
- Use **Tailwind utility classes** for layout, spacing, and flex/grid positioning
  (`className="flex justify-between items-center mb-2"`).
- Keep the two concerns separate: Mantine for component behavior/variants, Tailwind for
  layout. Avoid inline `style={{...}}` except for small one-offs where a utility doesn't
  exist (e.g. icon sizing).
- The app is **dark-mode first** (`MantineProvider defaultColorScheme="dark"`) — pick
  colors that work on a dark background. For borders and surfaces use Mantine's
  palette variables (`border-(--mantine-color-dark-4)`), not Tailwind grays.
- Shared visual defaults live in the **Mantine theme** (`src/theme.ts`): cards are
  bordered, `radius="lg"`, no shadow; controls use `radius="md"`. Don't override
  these per page — change the theme instead.
- Mantine styles override Tailwind on Mantine components (margins, borders, font
  size); use Mantine props (`mt`, `fz`, `c`) there and Tailwind on plain elements.
- **Button hierarchy:** one filled button per view for the primary action;
  `variant="default"` for secondary actions (Cancel, Back, Edit); `variant="light"`
  for repeated "add" actions inside content (Add exercise, + Set);
  `variant="subtle"` only for icon buttons.
- Use **sentence case** for all labels and buttons ("Add exercise", "Workout name").
- **No hardcoded UI text.** Every user-visible string (labels, placeholders,
  `aria-label`s, validation and error messages, notifications) lives in the
  language files under `src/i18n/` (`en.ts` defines the `Translations` shape,
  `lt.ts` must match it — add every new key to both) and is read through `t`
  from `src/i18n/translations.ts` (`t.common.cancel`). Read `t` at render
  time, never copy its strings into module-level constants, or they won't
  change with the language.
  Text that includes values is a function (`t.common.exerciseCount(3)`);
  put the whole sentence in the function rather than gluing fragments
  together in the component, so other languages can reorder it. Reuse
  `t.common` keys for words that repeat across pages.
- Sub-pages (anything below home) are wrapped in **`PageLayout`**: it provides the
  back button/title bar (bottom on phones, top from `sm`) and the shared content
  width — don't set page widths yourself.
- Format dates only with the helpers in **`src/utils/dates.ts`** (`formatDate`,
  `formatDateTime`, `formatFullDate`), never ad-hoc `format()`/`toLocaleString()`.
- Text is left-aligned by default; `#root` must not set `text-align`.

## Formatting & Conventions

- 2-space indentation, **double-quoted** strings, semicolons, trailing commas in
  multiline literals (matches existing files).
- `camelCase` for variables/functions, `PascalCase` for components/types/interfaces.
- Keep imports grouped: external packages first, then local modules (`../store/db`,
  `../hooks/...`).
- **Comments are rare — the default is none.** Code should explain itself
  through clear names and small functions. Before adding a comment, ask whether
  a reader who knows React, TypeScript and the libraries above would get it
  wrong without it; if not, leave it out. When unsure, leave it out.
  - Don't add doc comments to components, hooks, props, interfaces or helpers
    as a matter of course — the name and type are the documentation.
  - Don't restate what the code does (`// Select the value on focus` above
    `onFocus={selectAll}`) or describe standard library/framework behavior
    (`/** The form only mounts while open */` on a Mantine `Modal`).
  - Do comment a non-obvious *why*, a workaround for a library or browser
    quirk (e.g. the `useFieldArray` rules note), or a constraint that would
    break things if "cleaned up" (e.g. why a callback ref is defined at module
    level). Keep it to one or two lines.
  - If a comment seems needed to explain *what* the code does, rename or
    restructure the code instead.
- Prefer small, pure helper functions and early returns over deeply nested conditionals.
- **Every `if` uses braces**, including one-line early returns, and is **followed by
  an empty line** before the next statement (no blank line needed when the `if` is the
  last statement in its block). Enforced by ESLint (`curly`,
  `padding-line-between-statements`); `npx eslint . --fix` applies both.

  ```ts
  if (!session) {
    return;
  }

  await db.sessions.update(session.id, changes);
  ```

- **Build `Map`s (and `Set`s) declaratively** by passing an array of entries to the
  constructor — don't create an empty `Map` and fill it with a `for` loop or
  `.set()` calls in a `reduce`.

  ```ts
  const colorById = new Map(
    templates.map((template) => [template.id, template.indicatorColor]),
  );
  ```

  When several items share a key, rely on later entries overwriting earlier ones:
  order the array so the entry you want to keep comes last (e.g. sort oldest →
  newest to keep the latest session per day). Use `flatMap` returning `[]` to skip
  items that have no key.

## Before Committing

- Run **`npm run lint`** (ESLint: JS recommended + typescript-eslint + react-hooks +
  react-refresh) and fix all errors.
- Run **`npm run build`** (`tsc -b && vite build`) — it must pass with no type errors.
- Run **`npm test`** (Vitest; tests sit next to the code as `*.test.ts`). On
  Windows, run it from a path with an uppercase drive letter (`C:\Code\…`):
  from `c:\…` Vitest loads its runner twice and every file fails with
  "Cannot read properties of undefined (reading 'config')".
- Keep components compatible with the **React Compiler**: follow the Rules of React (no
  mutating props/state, no conditional hooks) so auto-memoization stays valid.
- Do not commit generated or ignored files (`dist`, `node_modules`, `*.local`).
