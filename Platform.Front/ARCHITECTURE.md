# 🧱 GamersCommunity Front — Angular 21 Architecture Guide

## 📘 Overview

This document defines the **architecture, structure, and naming best practices** used in the **GamersCommunity** project.  
The goal is to ensure a **clean, maintainable, and consistent codebase** for all developers joining the team.

---

## 🚀 Tech Stack

| Element          | Version / Technology                 | Description                                                  |
| ---------------- | ------------------------------------ | ------------------------------------------------------------ |
| Framework        | **Angular 21**                       | Using _standalone components_                                |
| Micro-frontends  | **Native Federation**                | Shell orchestrates game remotes at runtime                   |
| State management | **Signals API** + `resource()`       | Native Angular signal-based stores                           |
| Routing          | **Standalone Routes** + resolvers    | `loadChildren`, `loadRemoteModule`, `resolve: { load }`      |
| Styling          | **SCSS**                             | Per component                                                |
| HTTP & Services  | **Angular HttpClient**               | + global interceptors                                        |
| UI               | **Nebular 17**                       | Theme, Auth, Security                                        |
| Structure        | **Clean Feature-Based Architecture** | Clear separation between `core/`, `shared/`, and `features/` |

---

## 🌐 Native Federation (Shell + Remotes)

### Shell — `Platform.Front`

The shell is the **host** application (port **4200**). It owns:

- Layout (header, footer, splash)
- Authentication (`AuthTokenService`: access token in memory, refresh cookie held by the Gateway)
- Global interceptors and security ACL
- Confirmation toasts: `successInterceptor` confirms every change the Gateway accepts, games included. Changes whose
  outcome is already on screen (chats, switches, ...) are listed in `success-kind.util.ts`. A page wanting a more precise
  message shows its own toast as soon as the call answers, and the automatic one gives way
- Transverse features (`home`, `users`, `games` catalogue)
- The list of games, read from the Platform at startup

The shell names **no game**. At startup, `GameRoutesService` reads `GET /api/platform/games` and adds one lazy route per
registered game, with its sections, its search and its breadcrumb. The remote is only contacted on the first visit, so a
game that is down never slows the shell. A game appears or disappears at the next page load, without a build.

Administrators see every registered game and can close one entirely under `/moderation/games`.

### Remotes — one front per game

Each game lives in its own repository and describes itself in `game.json` (Core `docs/GAME_REGISTRATION.md`): remote name,
exposed module, export, logo, sections and API routes.

The remote **exposes routes** via federation (`./Routes`).

### Local development

```bash
npm run dev                              # shell :4200
# then `npm start` in the front of each game, with its consumer running so that it registers
```

---

## 🧩 Project Structure (Shell)

```
src/
 ├── app/
 │   ├── core/
 │   │   ├── guards/
 │   │   ├── interceptors/
 │   │   ├── layout/
 │   │   ├── security/          # Site and game roles of the session
 │   │   └── stores/            # LoadingStore (global loader)
 │   │
 │   ├── features/
 │   │   ├── home/
 │   │   ├── users/
 │   │   └── games/             # catalogue Platform (stays in the shell)
 │   │
 │   ├── shared/
 │   │   ├── components/
 │   │   ├── services/          # base.service.ts
 │   │   └── utils/             # promise.utils.ts
 │   │
 │   ├── app.config.ts
 │   └── app.routes.ts
 │
 ├── bootstrap.ts               # Angular bootstrap (after federation init)
 ├── main.ts                    # initFederation → bootstrap
 └── environments/
```

### Remote structure (example WoW)

```
WorldOfWarcraft.Front/src/app/
 ├── core/
 ├── shared/
 ├── features/
 │   └── classes/
 │       ├── dto/
 │       ├── models/
 │       ├── services/          # HTTP layer
 │       └── stores/            # resource() stores
 ├── pages/
 │   └── home-container/
 │       ├── home-container.component.ts
 │       └── home.resolver.ts
 └── world-of-warcraft.routes.ts
```

---

## ⚡ State Management with Signals

Stores are `@Injectable()` classes using `signal()`, `computed()`, and **`resource()`**.  
They **inject HTTP services** and expose `reload()` / `loaded()` for resolvers.

### Store pattern

```ts
@Injectable()
export class ClassesStore {
    public readonly classes = resource({
        loader: () => firstValueFrom(this.classesService.list()),
        defaultValue: [],
    });

    private readonly classesService = inject(ClassesService);

    public reload(): void {
        this.classes.reload();
    }

    public async loaded(): Promise<void> {
        return PromiseUtils.waitUntilFalse(() => this.classes.isLoading());
    }
}
```

### Page components consume stores directly

```ts
export class HomeContainerComponent {
    public readonly classesStore = inject(ClassesStore);
}
```

Register scoped stores in route `providers`:

```ts
{
    path: "",
    providers: [ClassesService, ClassesStore],
    resolve: { load: homeResolver },
    loadComponent: () => import("./home-container.component").then((m) => m.HomeContainerComponent),
}
```

---

## 🧭 Route Resolvers

Resolvers preload data **before** the route activates, using stores:

```ts
export const homeResolver: ResolveFn<void> = async () => {
    const loadingStore = inject(LoadingStore);
    const classesStore = inject(ClassesStore);

    loadingStore.loading.set(true);
    try {
        classesStore.reload();
        await classesStore.loaded();
    } finally {
        loadingStore.loading.set(false);
    }
};
```

Shell routes wrap main content with `gamesResolver` to preload the games menu.

---

## 📦 Naming Conventions

| Type        | File Naming                   | Example                       | Associated Class        |
| ----------- | ----------------------------- | ----------------------------- | ----------------------- |
| Component   | `xxx.component.ts`            | `user-profile.component.ts`   | `UserProfileComponent`  |
| Service     | `xxx.service.ts`              | `classes.service.ts`          | `ClassesService`        |
| Store       | `xxx.store.ts`                | `classes.store.ts`            | `ClassesStore`          |
| Resolver    | `xxx.resolver.ts`             | `home.resolver.ts`            | `homeResolver`          |
| Model / Dto | `xxx.model.ts` / `xxx.dto.ts` | `class.model.ts`              | `WowClass`              |
| Routes      | `xxx.routes.ts`               | `world-of-warcraft.routes.ts` | `worldOfWarcraftRoutes` |

---

## 🔥 Summary

| Principle        | Best Practice                                         |
| ---------------- | ----------------------------------------------------- |
| **Architecture** | Shell + Native Federation remotes per game            |
| **State**        | Signal stores with `resource()`, services for HTTP    |
| **Routing**      | Resolvers `resolve: { load }` + lazy / remote loading |
| **Components**   | 100% standalone; pages inject stores directly         |
| **Shared layer** | BaseService, PromiseUtils, LoadingStore               |

---

📅 **Last updated:** June 2026  
🧠 **Maintainer:** GamersCommunity Frontend Team
