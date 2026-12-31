"""Lets yt-dlp cut SponsorBlock segments without ffprobe.

yt-dlp reads the video's duration with ffprobe before it cuts. The app only includes FFmpeg, which prints the same value.
"""
import re
import subprocess

from yt_dlp.postprocessor.ffmpeg import FFmpegPostProcessor
from yt_dlp.utils import Popen

_original = getattr(FFmpegPostProcessor, '_get_real_video_duration', None)


def _get_real_video_duration(self, filepath, fatal=True):
    if not self.probe_available:
        _, stderr, _ = Popen.run(
            [self.executable, '-hide_banner', '-i', filepath],
            text=True, encoding='utf-8', errors='replace',
            stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
        match = re.search(r'Duration: (\d+):(\d+):(\d+(?:\.\d+)?)', stderr)
        if match:
            hours, minutes, seconds = match.groups()
            return int(hours) * 3600 + int(minutes) * 60 + float(seconds)
    return _original(self, filepath, fatal)


if _original:
    FFmpegPostProcessor._get_real_video_duration = _get_real_video_duration
