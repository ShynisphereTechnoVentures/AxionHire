import json, sys
from collections import Counter, deque
from bisect import bisect_left
import heapq, math

def solve(d):
    h=len(d); w=len(d[0]); seen=set(); count=0
    for r in range(h):
        for c in range(w):
            if not d[r][c] or (r,c) in seen: continue
            count+=1; seen.add((r,c)); q=[(r,c)]
            while q:
                x,y=q.pop()
                for a,b in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                    if 0<=a<h and 0<=b<w and d[a][b] and (a,b) not in seen:
                        seen.add((a,b)); q.append((a,b))
    return count

if __name__ == "__main__":
    print(json.dumps(solve(json.load(sys.stdin)), separators=(",", ":")))
