import json
import unittest
from nebula_service import suggestions


class NebulaServiceTests(unittest.TestCase):
    def test_suggestions_are_unique(self):
        values = suggestions("git")
        self.assertEqual(len(values), len(set(values)))


if __name__ == "__main__":
    unittest.main()
