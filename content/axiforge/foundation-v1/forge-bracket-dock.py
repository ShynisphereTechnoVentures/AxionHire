import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    stack=[]; pairs={")":"(","]":"[","}":"{"}
    for c in d:
        if c in "([{": stack.append(c)
        elif not stack or stack.pop()!=pairs[c]: return False
    return not stack

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
