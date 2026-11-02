import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    a=d+[0]; stack=[]; best=0
    for i,h in enumerate(a):
        while stack and a[stack[-1]]>h:
            height=a[stack.pop()]; width=i-(stack[-1]+1 if stack else 0); best=max(best,height*width)
        stack.append(i)
    return best

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
