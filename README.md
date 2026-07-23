# TotmList

TotmList is a lightweight Windows desktop task and calendar assistant for people who collect work requests from many places: email, Teams, meetings, Freshdesk, OneNote, colleagues, and their own notes.

It is not a general productivity suite. It is designed to stay open on the desktop, keep daily work visible, and reduce the amount of typing needed to keep track of tasks.

## Features

- Task cards with title, source, progress, priority, due date, and OneNote link
- Collapsed task view for quick scanning
- Expand and collapse individual tasks, or expand/collapse all
- Active tasks and completed tasks are separated automatically
- One-click completion moves tasks into the completed section
- Editable progress field with common defaults and custom text support
- Priority markers with visual badges
- Search across title, source, progress, OneNote link, priority, and due date
- Clickable OneNote links
- Local autosave with no save button
- Calendar tab with month selection and per-day notes
- Weekend highlighting in the calendar
- Always-on-top toggle
- Local JSON storage

## Download

For regular users, download the latest ZIP from GitHub Releases:

`TotmList_2026-07-21_win-x64.zip`

Unzip the folder first, then run:

`TotmList.exe`

The Windows x64 release package is self-contained, so users should not need to install the .NET Desktop Runtime separately.

## Data Storage

TotmList stores task and calendar data locally on each user's computer.

Default data folder:

`%LOCALAPPDATA%\AI Desktop Work Assistant`

Files used by the app:

- `tasks.json`
- `calendar.json`
- `error.log`

The release ZIP does not include the developer's personal task or calendar data.

## Current Status

This is an MVP release. It is usable for daily task tracking and calendar notes, but some planned AI features are not included yet.

Included in this release:

- Manual task creation and editing
- Search
- Autosave
- OneNote links
- Priority badges
- Calendar notes
- Completed task section
- Always-on-top mode
- Self-contained Windows x64 ZIP package

Planned future ideas:

- AI quick-add from natural language
- Email parsing into tasks
- Keyboard shortcuts
- Aging reminders for long-running tasks
- Daily task statistics
- Dark theme

## Requirements

- Windows 10 or Windows 11
- x64 Windows machine

## Build From Source

This project is a WPF desktop app built with .NET.

```powershell
dotnet build .\WorkAssistant\WorkAssistant.csproj
```

To create a self-contained Windows x64 release:

```powershell
dotnet publish .\WorkAssistant\WorkAssistant.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o .\outputs\TotmList-win-x64-self-contained
```

## Notes

- The app is intentionally local-first.
- There is no cloud sync in this version.
- Each user has their own task and calendar data.
- If the app cannot start, check `error.log` in the local data folder.

