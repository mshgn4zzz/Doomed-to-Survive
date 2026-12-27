"""Fit turn controls to matching cuffs, eyes, shoes and silhouette features.
The source drawings are observations. Only the motion of the grid is fitted.
"""
import numpy as np
from PIL import Image


def average(values, times=1):
    for _ in range(times):
        for axis in (0, 1):
            prev = np.take(values, np.maximum(0, np.arange(values.shape[axis])-1), axis=axis)
            next_ = np.take(values, np.minimum(values.shape[axis]-1, np.arange(values.shape[axis])+1), axis=axis)
            values = .25 * (prev + 2 * values + next_)
    return values


def bilinear(field, across, height):
    u = np.clip(across,0,field.shape[1]-1.001)
    v = np.clip(height,0,field.shape[0]-1.001)
    a, b = u.astype(int), v.astype(int)
    du, dv = (u-a)[...,None], (v-b)[...,None]
    left = field[b,a] * (1-dv) + field[b+1,a] * dv
    right = field[b,a+1] * (1-dv) + field[b+1,a+1] * dv
    return left + du * (right-left)


class Features:
    grid = 4
    half = 66

    def __init__(self, source, pivot):
        h,w = source.shape[:2]
        x = (np.arange(2*self.half+1) - self.half)*self.grid*h/1000 + pivot
        y = np.arange(1000//self.grid+1)*self.grid*h/1000
        # The 4 mm neighbourhood describes material transitions, including fine dark seams.
        scores = []
        for j in (-1, 0, 1):
            for i in (-1, 0, 1):
                u, v = x + i*h/840, y + j*h/840
                indices = np.clip(u.astype(int),0,w-1)
                col = source[np.clip(v.astype(int),0,h-1)][:,indices].astype(float)/255
                r,g,b,alpha = col.transpose(2,0,1)
                mask = alpha * ((u>=0) & (u<w)) * ((v>=0) & (v<h))[:,None]
                bright = np.clip((r-.61)*5,0,1)
                skin = bright * np.clip((r-b-.07)*7,0,1)
                hair = np.clip((r-g-.06)*6,0,1) * (1-skin)
                ink = np.clip((.209-.4*r-.6*g)*8,0,1)
                scores.append(np.stack([mask,mask*skin,mask*hair*.47,mask*ink*.71,
                                        mask*(.51*r+.36*g+.13*b)],axis=-1))
        base = np.mean(scores,axis=0)
        self.scales = []
        for radius in (5,2,0):
            values = average(base,radius)
            down,right = np.gradient(values,self.grid,axis=(0,1))
            self.scales.append(np.concatenate([values,right,down],axis=2))

    def measure(self, x, y, stage, reflect=False):
        sign = -1 if reflect else 1
        data = bilinear(self.scales[stage], self.half+sign*x/self.grid, y/self.grid)
        return data[:,:,:5], data[:,:,5:10]*sign, data[:,:,10:]


def observe(root, frames):
    sheets, output = {}, {}
    for entry in (root / 'Frames/Atlas.txt').read_text().splitlines():
        if not entry.strip():
            continue
        page, name, x, y, w, h, _, *offset = entry.split()
        if name not in frames:
            continue
        if page not in sheets:
            sheets[page] = np.asarray(Image.open(root/f'Frames/{page}.png').convert('RGBA'))
        x, y, w, h = map(int,(x,y,w,h))
        bottom = sheets[page].shape[0] - y
        pivot = int(offset[0]) if offset else w * .5
        output[name] = Features(sheets[page][bottom-h:bottom,x:x+w],pivot)
    return output


def solve(a, b, x, y, horizontal, vertical, reflected):
    """Estimate a small residual movement around each authored correspondence."""
    u,v = np.meshgrid(x,y)
    dx,dy = horizontal.copy(),vertical.copy()
    for stage,(passes,window,step,regularity) in enumerate(((5,3,5.5,.00025),(4,2,4,.00046),(3,2,2,.00072))):
        source,gx,gy = a.measure(u,v,stage)
        for _ in range(passes):
            target,hx,hy = b.measure(u+dx,v+dy,stage,reflected)
            d = source-target
            ix,iy = .37*gx + .63*hx, .37*gy + .63*hy
            weight = 1/(1+.58*d*d)
            terms = np.stack([(m*n*weight).sum(2) for m,n in
                              [(ix,ix),(iy,iy),(ix,iy),(ix,d),(iy,d)]],axis=-1)
            xx, yy, xy, sx, sy = average(terms,window).transpose(2,0,1)
            xx+=regularity
            yy+=regularity*1.21
            norm = np.maximum(xx*yy-xy*xy, 1e-10)
            ax = (sx*yy-sy*xy)/norm
            ay = (sy*xx-sx*xy)/norm
            k = step/np.sqrt(ax**2+ay**2+step**2)
            correction = average(np.stack([dx-horizontal+ax*k,dy-vertical+ay*k],axis=-1))
            dx = horizontal + np.clip(correction[:,:,0], -22,22)
            dy = vertical + np.clip(correction[:,:,1], -15,15)
    return dx,dy
