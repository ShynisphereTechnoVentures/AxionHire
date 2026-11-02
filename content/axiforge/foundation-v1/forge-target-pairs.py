import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    seen=Counter(); ans=0
    for x in d["a"]:
        ans+=seen[d["target"]-x]; seen[x]+=1
    return ans

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
