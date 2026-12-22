# OpenMemory Guide

Living index for TokoPro workspace: TokoProBlaze, TokoPro-Monitor, TokoPro-ImageServer.

## User Defined Namespaces
- [Leave blank - user populates]

## Overview

TokoPro Monitor is a Tauri + React desktop app that reads the legacy TokoPro MySQL database directly. TokoPro-ImageServer stores product photos. TokoProBlaze.Modern is the Blazor migration of master data.

## Architecture

- Monitor UI: React screens in `TokoPro-Monitor/src`, Tauri commands in `src-tauri`.
- Targets: desktop (Windows/macOS) + Android phone/tablet (`src-tauri/gen/android`, `bun run android:dev` / `android:build`).
- Icons: regenerate with `bun run icon` from `src/assets/icons/tpmonitor-icon.svg` (includes Android mipmaps + iOS).
- Flow: DB setup → login (`tbuser`) → AppShell/dashboard.
- Dashboard data comes from `tbfakturjual`, `tblunasjual_item`, `tbpesanjual`, `tbbarang`, `tbqty`, `tbpelanggan`.
- Auth compares MD5(password) to `tbuser.PasswdMD5`; session is in-memory for the app lifetime.
- Watcher polls invoice/order snapshots and emits `sales-orders-changed`.

## Components

- `LoginView`: login form after DB setup, before dashboard.
- `DashboardView`: operational dashboard with achievement KPIs, problem KPIs, 14-day sales trend, invoice/order status, unpaid invoices, critical stock, uninvoiced orders.
- `AppShell`: desktop/tablet left sidebar; phone uses top bar + drawer + bottom tabs (safe-area aware).
- `ThemeSwitcherCard`: light/dark/system toggler in Pengaturan; persists via Tauri `get_theme` / `save_theme`.
- `SettingsView`: full-page pengaturan (`max-w-6xl`, 2-col grid); `DatabaseConfigCard` shared with first-run `DatabaseSetupView`.
- `InventoryListView` / `SalesOrderListView`: full lists, not the dashboard.

## Patterns

- Reusable UI: `StatCard`, `Panel`, `StatusBreakdown`, `SalesTrendChart`, `ThemeSwitcherCard`.
- Theme: light (default) / dark / system via `ThemeProvider` + CSS tokens (`surface`, `fg`, `border`, `accent`); preference in `config.toml` (`theme`) and localStorage cache for FOUC.
- Money and dates formatted with `src/lib/format.ts` (`id-ID`).
- Dashboard queries live in `src-tauri/src/dashboard.rs`.
- Auth lives in `src-tauri/src/auth.rs` with commands `login`, `logout`, `get_auth_session`.
