"""Timing tests use monotonic millisecond samples, not sleeps."""

import unittest

from sequence import Sequence, Step


class SequenceTests(unittest.TestCase):
    def setUp(self):
        self.steps = [Step("A", 1, 200), Step("B", 3, 400)]
        self.run = Sequence(self.steps, 2, preview=False)

    def test_exact_order_and_timing(self):
        sent = []
        for now in [100, 299, 300, 699, 700, 899, 900, 2000]:
            self.run.tick(now, lambda target, button: sent.append((now, target, button)))
        self.assertEqual(sent, [(100, "A", 1), (300, "B", 3),
                                (700, "A", 1), (900, "B", 3)])
        self.assertTrue(self.run.done)

    def test_preview_highlights_without_sending(self):
        sent = []
        preview = Sequence(self.steps, 1, preview=True)
        self.assertEqual(preview.tick(0, lambda *event: sent.append(event)), 0)
        self.assertIsNone(preview.tick(199, self.fail))
        self.assertEqual(preview.tick(200, lambda *event: sent.append(event)), 1)
        self.assertEqual(sent, [])

    def test_unlimited_run_skips_backlog(self):
        sent = []
        loop = Sequence(self.steps, 0, preview=False)
        for t in [0, 50000, 50000, 50400]:
            loop.tick(t, lambda pt, button: sent.append(pt))
        self.assertEqual(sent, ["A", "B", "A"])

    def test_reject_invalid_plan(self):
        for steps, rounds in [([], 1), (self.steps, -1), (self.steps, 10000),
                              ([Step("A", 1, 0)], 1), ([Step("A", 1, 600001)], 1),
                              ([Step("A", 0, 200)], 1)]:
            with self.subTest(steps=steps, rounds=rounds):
                with self.assertRaises(ValueError):
                    Sequence(steps, rounds, preview=False)

    def test_pause_preserves_remaining_wait(self):
        self.run.tick(10, lambda *_: None)
        self.run.set_paused(True, 90)
        sent = []
        self.run.tick(700, lambda pt, _: sent.append(pt))
        self.run.set_paused(False, 900)
        self.run.tick(1019, lambda pt, _: sent.append(pt))
        self.assertFalse(sent)
        self.run.tick(1020, lambda pt, _: sent.append(pt))
        self.assertEqual(sent, ["B"])
