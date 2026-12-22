-- Organize local music files with reusable tags.
CREATE TABLE IF NOT EXISTS music_tags (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  name TEXT NOT NULL COLLATE NOCASE UNIQUE
);
CREATE TABLE IF NOT EXISTS music_track_tags (
  track_file TEXT NOT NULL,
  tag_id INTEGER NOT NULL,
  PRIMARY KEY (track_file, tag_id),
  FOREIGN KEY (tag_id) REFERENCES music_tags(id) ON DELETE CASCADE
);
CREATE INDEX IF NOT EXISTS idx_music_track_tags_tag ON music_track_tags(tag_id);
