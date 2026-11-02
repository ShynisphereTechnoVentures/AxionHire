import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    return bisect_left(d["a"],d["target"])

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
