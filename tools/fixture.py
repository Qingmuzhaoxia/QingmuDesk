"""Only synthetic data for the read-only music library test. Never open a user's database."""
import json
import sqlite3
import sys
from pathlib import Path


def main():
    target = Path(sys.argv[1]).resolve()
    if target.name != 'sample-library.db' or target.exists():
        raise SystemExit("Expected a new sample-library.db in the isolated test directory")
    data = {
        "historyTracks": ("100", {"id": "100", "name": "Sample", "artists": [{"name": "Artist"}],
                                  "duration": 60000, "playtime": 1}),
        "historyPlaylists": ("200", {"name": "我喜欢的音乐"}),
        "playlistTrackIds": ("200", {"trackIds": [{"id": "100"}]}),
    }
    with sqlite3.connect(target) as db:
        for table, (key, payload) in data.items():
            db.execute(f"CREATE TABLE {table} (id TEXT, playtime INTEGER, jsonStr TEXT)")
            db.execute(f"INSERT INTO {table} VALUES (?, ?, ?)", (key, 1, json.dumps(payload, ensure_ascii=False)))
        db.execute("CREATE TABLE dbTrack (id TEXT, jsonStr TEXT)")


if __name__ == '__main__':
    main()
