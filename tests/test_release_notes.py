"""Verify first and subsequent release notes."""

import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from scripts.release_notes import merge_title, release_notes


class ReleaseNotesTests(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.addCleanup(self.directory.cleanup)
        self.changelog = Path(self.directory.name) / "CHANGELOG.md"
        self.changelog.write_text("# Changes\n\n## Unreleased\n\n### Added\n\n- Dashboard\n", encoding="utf-8")

    def test_first_release_uses_changelog(self):
        with patch("scripts.release_notes.git", return_value=""):
            self.assertIn("### Added\n\n- Dashboard", release_notes("0.1.25", self.changelog))

    def test_later_release_uses_merge_titles_and_compare_link(self):
        with patch("scripts.release_notes.git", side_effect=[
            "v0.1.25",
            "Merge pull request #2 from branch\n\nImprove dashboard\x00",
        ]):
            notes = release_notes("0.2.26", self.changelog)
        self.assertIn("- Improve dashboard", notes)
        self.assertIn("compare/v0.1.25...v0.2.26", notes)

    def test_merge_title_uses_pull_request_subject(self):
        self.assertEqual("Fix rendering", merge_title("Merge pull request #3\n\nFix rendering"))


if __name__ == "__main__":
    unittest.main()
