import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    freq=Counter({0:1}); s=ans=0
    for x in d["a"]:
        s+=x; ans+=freq[s-d["target"]]; freq[s]+=1
    return ans

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
