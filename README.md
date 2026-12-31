# HappyNewYear

SCNET(生存战争联机版)跨年活动模组。作用域为 `server`，玩家无需下载。
A server-only New Year event mod. Players don't need to download anything.

## 活动流程 / Timeline (default: Asia/Shanghai, 2027-01-01)

| Time | Event |
| --- | --- |
| 23:00 / 23:30 / 23:50 | 公告 / announcements |
| 23:59 | 天黑 + 倒计时 (60, 30, 10–1) / night and countdown |
| 00:00–00:03 | 三幕烟花秀 + 全员祝福横幅 / three-act show and banner |
| 00:03–01:00 | 迟到玩家收到横幅和小型烟花 / late joiners get a banner and short volley |
| Jan 1–3 | 每天赠送 5 个烟花（创造模式除外）/ daily gift of 5 fireworks (not in Creative) |

The gift starts at midnight on January 1.

## Build

1. Add the SDK references in `HappyNewYear/HappyNewYear.csproj` (developed against SCNET GameVersion 0.2.6).
2. `dotnet build HappyNewYear.slnx -c Release`
3. The package is written to `HappyNewYear/bin/Release/net10.0/packages/`.

## Install

1. Back up the world, then import the `.scpkg` and enable it for that world.
2. Restart the server.
3. Optional environment variables: `HNY_TIMEZONE` (default `Asia/Shanghai`), `HNY_DATE` (default `2027-01-01`).
4. The game has its own New Year show. To avoid running both, set `NewYearCelebrationLastYear` to `2027`
   in the server's settings while the server is stopped.

## Server console

| Command | Effect |
| --- | --- |
| `newyear status` | stage, time zone, time remaining, players online |
| `newyear preview` | 30-second rehearsal; no gifts, doesn't change the time of day (use `time set night` first) |
| `newyear stop` | stop the preview and pause the event until `start` or a restart |
| `newyear start` | resume |

## Notes

- `canRemoveFromWorld` is `true`: the mod only stores the gift record in the world's extension data.
  Test removal on a copy of the world before relying on it.
- Announcement text is bilingual and fixed in `Celebration.cs`.
