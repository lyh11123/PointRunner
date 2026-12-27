"""PointRunner timing model."""

from typing import NamedTuple


class Step(NamedTuple):
    target: object
    button: int
    wait: int


class Sequence:
    def __init__(self, steps, rounds, preview):
        self.steps = tuple(steps)
        if not self.steps or not 0 <= rounds <= 9999:
            raise ValueError("Invalid steps or loop count")
        if any(s.button not in (1, 3) or not 100 <= s.wait <= 600000 for s in self.steps):
            raise ValueError("Invalid button or interval")
        self.rounds = rounds
        self.preview = preview
        self.count = 0
        self.due = 0
        self.paused_at = None

    @property
    def done(self):
        return self.rounds != 0 and self.count >= self.rounds * len(self.steps)

    def tick(self, now, send):
        if self.done or self.paused_at is not None or now < self.due:
            return
        index = self.count % len(self.steps)
        step = self.steps[index]
        if not self.preview:
            send(step.target, step.button)
        self.count += 1
        self.due = now + step.wait
        return index

    def set_paused(self, paused, now):
        if paused and self.paused_at is None:
            self.paused_at = now
        elif not paused and self.paused_at is not None:
            self.due += now - self.paused_at
            self.paused_at = None
