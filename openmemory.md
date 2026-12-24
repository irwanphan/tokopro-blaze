# OpenMemory Guide

Living index for TokoPro workspace: TokoProBlaze, TokoPro-Monitor, TokoPro-ImageServer.

## User Defined Namespaces
- [Leave blank - user populates]

## Overview

TokoPro Monitor is a Tauri + React desktop app that reads the legacy TokoPro MySQL database directly. TokoPro-ImageServer stores product photos. TokoProBlaze.Modern is the Blazor migration of master data.

## Architecture

- Monitor UI: feature-based React in `TokoPro-Monitor/src/features` + `shared`; Tauri commands in `src-tauri`.
- Path alias `@/` → `src/` (Vite + tsconfig).
- Targets: desktop (Windows/macOS) + Android phone/tablet (`src-tauri/gen/android`, `bun run android:dev` / `android:build`).
- Icons: regenerate with `bun run icon` from `src/assets/icons/tpmonitor-icon.svg` (includes Android mipmaps + iOS).
- Flow: DB setup → login (`tbuser`) → AppShell/dashboard (screen state in `App.tsx`, not URL router).
- Dashboard data comes from `tbfakturjual`, `tblunasjual_item`, `tbpesanjual`, `tbbarang`, `tbqty`, `tbpelanggan`.
- Auth compares MD5(password) to `tbuser.PasswdMD5`; session is in-memory for the app lifetime.
- Watcher polls invoice/order snapshots and emits `sales-orders-changed`.

## Components

- `features/auth/pages`: `LoginPage`, `SetupPage` (first-run DB).
- `features/dashboard/pages/DashboardPage` + dashboard widgets (`AttentionListModal`, `IssueTable`, `SalesTrendChart`, `StatusBreakdown`).
- `features/orders|inventory|sql|logs|settings/pages`: list/settings/SQL/Log Events pages; inventory detail/barcode under `inventory/components`.
- `features/logs/pages/LogEventsPage`: baca `tblog` (filter tanggal + Tipe Log select + cari); Tauri `list_log_events` (`tipeLog` case-insensitive: baru/ubah/hapus/cetak/login/backup/keluar).
- `shared/layout/AppShell`: desktop/tablet sidebar; phone top bar + bottom tabs.
- `shared/components/ui`: `Panel`, `StatCard`, `Input`, `Select`, `formControl` (`FORM_CONTROL_H`, `formCardLabelClass`, `formCardFieldClass`).
- `features/settings/components`: `ThemeSwitcherCard`, `DatabaseConfigCard`, image server cards (also used by `SetupPage`).

## Patterns

- Feature layout: `features/<domain>/pages` + optional `components`; shared UI in `shared/`.
- Screen nav (no React Router): `AppScreen` in AppShell + conditional pages in `App.tsx` (`logs` → LogEventsPage).
- Form controls: text/date/search/password/number → `Input`; dropdown → `Select` (appearance-none + ChevronDown). Form cards use `formCardLabelClass`/`formCardFieldClass`. Keep native for checkbox, file, textarea, and compact barcode numeric fields.
- Theme: light (default) / dark / system via `ThemeProvider` + CSS tokens (`surface`, `fg`, `border`, `accent`); preference in `config.toml` (`theme`) and localStorage cache for FOUC.
- SQL Executor: last successful query persisted in `localStorage` key `tokopro-monitor.sql.last` and used as editor default; Kosongkan clears the textarea only. Cell formatting in `sql_executor.rs` decodes MySQL `DECIMAL` via `rust_decimal` (Qty/HargaBeli/HargaJual/Margin).
- Money and dates formatted with `src/lib/format.ts` (`id-ID`).
- Dashboard queries live in `src-tauri/src/dashboard.rs`.
- Auth lives in `src-tauri/src/auth.rs` with commands `login`, `logout`, `get_auth_session`.
