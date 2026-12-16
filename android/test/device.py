"""PointRunner device regression for a disposable, isolated Android-x86 9 VM only.
See TESTING.md for the required layout and initial state. No installation or permission changes.
"""
from pathlib import Path
import re
import sys
import time

from adb_shell.adb_device import AdbDeviceTcp

FIXTURE = 'io.github.lyh11123.testtarget'
APP = 'io.github.lyh11123.pointrunner'
DEVICE = AdbDeviceTcp('127.0.0.1', 15555, default_transport_timeout_s=15)
OUT = Path(__file__).resolve().parents[1] / 'build' / 'evidence'


def shell(command):
    return DEVICE.shell(command, timeout_s=30).strip()


def check(condition, label):
    if not condition:
        raise RuntimeError('FAIL ' + label)
    print('PASS', label, flush=True)


def foreground():
    line = shell('dumpsys window windows | grep mCurrentFocus')
    return FIXTURE + '/' in line


def guarded(commands):
    if not foreground():
        raise RuntimeError('Test target lost focus')
    shell(commands)


def record():
    guarded('input tap 488 152; sleep 0.35; input tap 215 286; sleep 0.4; '
            'input tap 488 152; sleep 0.35; input tap 215 664; sleep 0.45')


def events():
    lines = shell('logcat -d -v time -s PointRunnerFixture:I')
    return [(point, int(ms)) for point, ms in re.findall(r'tap=([AB]) index=\d+ elapsedMs=(\d+)', lines)]


def screenshot(name):
    if not foreground():
        raise RuntimeError('Only the synthetic fixture may be captured')
    OUT.mkdir(exist_ok=True, parents=True)
    file = '/data/local/tmp/pointrunner-check.png'
    shell('screencap -p ' + file)
    DEVICE.pull(file, str(OUT / (name + '.png')))


def main():
    if sys.argv[1:] != ['--isolated-vm']:
        raise SystemExit('Specify --isolated-vm only on the isolated test machine')
    DEVICE.connect(read_timeout_s=5)
    check(shell('getprop ro.hardware') == 'android_x86_64' and
          shell('getprop ro.product.model').startswith('Standard PC') and
          shell('getprop ro.build.version.sdk') == '28', 'Android-x86 9 test VM')
    check(shell('wm size').endswith('540x960') and shell('wm density').endswith('160'), 'fixture geometry')
    check(foreground() and APP + '}' in shell('dumpsys window windows | grep "Window #"'),
          'fixture and toolbar visible')
    start = len(events())
    record()
    check(len(events()) == start, 'pick without delivery')
    guarded('input tap 488 201; sleep 0.5; input tap 380 209; input tap 370 327; input tap 161 412')
    screenshot('delays')
    guarded('input tap 245 115; sleep 0.5; input tap 484 250; sleep 3.6')
    run = events()[start:]
    print('Fixture events', run)
    check(''.join(e[0] for e in run) == 'ABAB', 'two rounds received in order')
    gaps = [b[1] - a[1] for a, b in zip(run, run[1:])]
    print('Observed gaps in ms', gaps)
    check(all(lo <= gap < lo + 900 for lo, gap in zip([600, 400, 600], gaps)),
          'waits after completion plus gesture and scheduling time')
    screenshot('two-rounds')
    guarded('input tap 226 881; input tap 482 204; sleep 0.35; input tap 61 208; '
            'input tap 469 325; input tap 270 117; sleep 0.45; input tap 484 248; '
            'sleep 0.65; input tap 488 254; sleep 2.2')
    check([e[0] for e in events()[start+4:]] == ['A'], 'paused beyond next deadline')
    screenshot('paused')
    guarded('input tap 482 250; sleep 2.5; input tap 486 300; sleep 0.35')
    ended = events()
    check([e[0] for e in ended[start+4:]] == ['A', 'B', 'A'], 'resume and wrap')
    time.sleep(2.1)
    check(ended == events(), 'no further taps after stop')
    guarded('input tap 220 880; input tap 480 248; sleep 0.7; am start -W -n ' + APP + '/.MainActivity')
    time.sleep(2.1)
    check(APP + '/' in shell('dumpsys window windows | grep mCurrentFocus'), 'editor in foreground')
    shell('am start -W -n ' + FIXTURE + '/.TargetActivity')
    time.sleep(0.7)
    guarded('input tap 485 249; sleep 1.0')
    check([e[0] for e in events()[len(ended):]] == ['A'], 'switching apps drops stale positions')
    screenshot('reset')


if __name__ == '__main__':
    try:
        main()
    finally:
        if DEVICE.available:
            DEVICE.close()
