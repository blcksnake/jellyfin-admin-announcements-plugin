# Changelog

 All notable changes to this project will be documented in this file.

## 0.2.0.9 - 2026-12-26

- Choose a banner refresh interval of 3 to 300 seconds in **Announcements > Settings**. The default stays at 3 seconds. Hidden tabs pause polling and refresh when you return. Thanks to @crocodile13 for #5.
- Enable temporary notifications for Jellyfin for Android TV and Wholphin in the same settings panel. This is off by default. Connected TVs can receive active announcements during playback. Existing targeting rules apply. Thanks to @StonieT for #7.
- Improve device targeting for Android tablets and iPads using desktop mode.

Tested on Jellyfin 12.4 with browser tests and simulated TV sessions. Physical TV display still needs confirmation.

## 0.2.0.8 - 2026-10-16

- Enforce announcement audience, user, role, and library access on the server. Anonymous callers receive only eligible announcements explicitly enabled for the login page; targeting lists and analytics are omitted from the public feed.
- Discard responses from an earlier login session and remove banners when credentials change. Resolve targeting on the server without repeated browser user/library lookups.
- Preserve dismissals through failed requests and viewer changes using opaque, viewer-specific content revisions. Remove legacy storage containing announcement text; existing dismissals reset once on upgrade. Retain the latest 512 dismissals per storage type.
- Preserve all supported audiences and hidden role/library rules when editing announcements.
- Flush announcement writes to a staging file before replacement, preserve malformed files for recovery, lock writes after unreadable storage, and report failed saves instead of silently accepting them.
- Batch analytics persistence every 30 seconds and apply an atomic, bounded aggregate throttle. Analytics remain unverified estimates; abrupt shutdown can lose the latest batch.
- Restrict web patch selections to deployment-approved index paths and reject symbolic links. Nonstandard installations require a local environment override.
- Update build CI to .NET 10 on Windows and Linux.
- Display zero-valued analytics correctly, avoid duplicate archived status badges, and improve message-editor and Cancel Edit contrast in the dark theme.

Thanks to @crocodile13 for reporting the targeting, login/dismissal, and storage/editor issues in #3, #4, and #6. The fixes in this release were independently implemented by the maintainer; those pull requests were not merged.

## 0.2.0.7 - 2026-09-17

- Added Jellyfin 12 support by moving the plugin to .NET 10 and the Jellyfin 12 API packages.
- Fixed HTTP 401 errors on the admin settings page and user targeting lookups under Jellyfin 12.
- Fixed initial banner rendering after signing in through Jellyfin Web.
- Fixed active-impression analytics being rate-limited immediately after the corresponding view event.
- Improved banner readability with a wider layout, more breathing room, clearer type hierarchy, preserved message line breaks, and a separated schedule row.
- Validated the release against Jellyfin 12.1 in Docker.

## 0.2.0.6 - 2026-04-18

- Added audience, device, role, and specific-user targeting for announcements.
- Added explicit exclude-device controls and live Jellyfin user picker controls in the admin targeting editor.
- Fixed user-targeted delivery so explicitly included users resolve correctly even when Jellyfin returns mixed GUID formats.
- Fixed cross-user leakage when switching accounts in the same browser session by clearing rendered banners on viewer/token changes.
- Fixed delayed post-login banner loading by invalidating stale viewer caches and re-polling immediately on auth/session changes.
- Expanded targeting summary output in the admin list to include excluded device segments and user targeting counts.
- Refreshed the admin page and banner visuals into a more consistent Jellyfin-friendly design system.
- Fixed config page rendering by injecting the scoped admin stylesheet at runtime so Jellyfin reliably applies the custom layout.
- Fixed Settings tab visibility so plugin settings and diagnostics sections display correctly when switched.
- Fixed small utility button styling so actions like Refresh users and Refresh no longer fall back to mismatched white host styling.
- **Security**: Added per-IP rate limiting on all anonymous analytics endpoints to prevent data poisoning and abuse.
- **Security**: Added hard cap (10,000) on active-impression tracking per announcement to prevent memory exhaustion.
- **Security**: Added maximum length and count validation on announcement fields (Title ≤ 200, Message ≤ 5000, Tags ≤ 50, UserIds ≤ 500, LibraryIds ≤ 100).
- **Security**: Added `IsIndexPathSafe()` guard to prevent admin-configured paths from targeting sensitive system files during banner injection.
- **Security**: Fixed `</body>` injection to use `LastIndexOf` instead of `Replace` to prevent duplicate script tags on malformed HTML.
- **Security**: Replaced `Math.random()` session ID generation with `crypto.getRandomValues()` for cryptographically random session tokens.
- **Security**: Replaced JS Injector assembly substring lookup with exact `string.Equals(..., Ordinal)` comparison to prevent name-spoofing by similarly-named assemblies.
- **Security**: Added error logging to `AnnouncementStore` data load/save operations so disk/permission failures are visible in server logs instead of silently swallowed.
- **Security**: Removed pinned `Microsoft.AspNetCore.Mvc.Abstractions 2.2.0` (EOL, CVE-2019-0657, CVE-2019-0980, CVE-2019-0981) — version now supplied transitively by Jellyfin.Controller.

## 0.2.0.5 - 2026-04-06

- Added announcement analytics for views, dismisses, and live active impressions.
- Added admin quick actions to duplicate, archive/unarchive, and enable/disable announcements.
- Added tag support for announcements, including cleaned-up tag entry and list filtering.
- Added an operational diagnostics panel showing injection mode, resolved path, startup time, and plugin version.
- Added branded logo metadata for Jellyfin catalog display and a repository banner for GitHub.
- Refined the admin list to surface lifecycle state, analytics counters, and cleaner announcement management.

## 0.2.0.4 - 2026-03-30

- **MAIN TESTING RELEASE**: v0.2.0.4 is the primary public testing build for the plugin.
- Verified repository-based install and update flow for Jellyfin plugin delivery.
- Confirmed production Linux and Docker deployment support when `jellyfin-web/index.html` is writable by the runtime user.
- Improved plugin settings UI visibility and readability in the admin panel.
- Added custom path configuration and verbose path logging for non-standard Jellyfin installs.
- Validated announcement CRUD, login-page visibility, dismiss behavior, and startup injection flow.

## 0.2.0.3 - 2026-03-30

- **FEATURE**: Added robust path resolution for non-standard Jellyfin installations via plugin configuration UI.
- Added `CustomWebPath` and `CustomIndexPath` configuration options in plugin settings.
- Added `EnablePathLogging` debug logging option to troubleshoot path resolution issues.
- Enhanced path resolution priority order: config settings > env vars > relative paths > hardcoded locations.
- Added `/opt/jellyfin` path candidate for Linux installations.
- Improved path resolution logging with verbose debug output when enabled.
- **API**: Added GET/POST `/Plugins/Announcements/Admin/PathConfig` endpoints for path configuration management.
- **UI**: Added "Plugin Settings" section in admin config page for path and logging configuration.
- Fully backward compatible - all new features are optional with sensible defaults.

## 0.2.0.2 - 2026-03-29

- Added explicit startup injection outcome handling and error logging when both JS Injector registration and index patch fallback fail.
- Refactored injection methods to return success/failure, improving operational diagnostics in production logs.
- Updated README prerequisites and troubleshooting to recommend JS Injector-first setup for Linux/container deployments.

## 0.2.0.1 - 2026-03-29

- Added cross-platform web index candidate detection for Linux/macOS/container layouts.
- Added support for `JELLYFIN_WEB_INDEX_PATH` and `JELLYFIN_WEB_DIR` environment overrides.
- Fixed release script publish target ambiguity when both `.sln` and `.csproj` are present.
- Added Docker-based Linux Jellyfin test environment and validated banner endpoints/injection.

## 0.2.0.0 - 2026-03-29

- Simplified admin model to severity-only (Info, Warning, Critical).
- Removed user-facing priority controls to reduce confusion.
- Added severity-based ordering in API/store and banner display.
- Fixed edit/save datetime-local timezone behavior that could hide active announcements.
- Fixed dismiss/edit interaction where announcements could disappear unexpectedly.
- Improved admin UX around edit mode and dismiss behavior.

## 0.1.0.0 - 2026-03-28

- Initial release.
- Added announcement CRUD endpoints and admin page.
- Added global banner rendering and dismiss behavior.
