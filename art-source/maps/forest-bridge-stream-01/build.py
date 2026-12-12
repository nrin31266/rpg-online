"""Convenience entry point for the approved bridge kit inside the official map."""
import runpy
from pathlib import Path
import sys
source=Path(__file__).resolve().parents[1]/'van-khe-thon'
sys.path.insert(0,str(source))
if __name__=='__main__':runpy.run_path(str(source/'build.py'),run_name='__main__')
