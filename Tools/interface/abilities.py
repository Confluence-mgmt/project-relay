"""Ability pictures: a hero in the middle of his move, drawn by shoot.py, and the force of it painted round him."""
import math
import numpy as np, cv2
from PIL import Image
from finish import paint, noise, kuwahara
N = 512
def grid(cx, cy): y, x = np.mgrid[0:N, 0:N].astype("f4"); return x-cx*N, y-cy*N
def screen(c, l): return 1-(1-np.clip(c, 0, 1))*(1-np.clip(l, 0, 1))
HOT = [(0, (.10, .01, 0)), (.35, (.75, .12, .02)), (.65, (1, .48, .08)), (.88, (1, .86, .42)), (1, (1, .99, .88))]; COLD = [(0, (0, .02, .10)), (.35, (.05, .22, .75)), (.65, (.20, .62, 1)), (.88, (.66, .93, 1)), (1, (1, 1, 1))]; GOLD = [(0, (.10, .04, 0)), (.35, (.62, .30, .04)), (.65, (1, .68, .18)), (.88, (1, .92, .55)), (1, (1, 1, .92))]; LEAF = [(0, (.02, .06, 0)), (.35, (.18, .42, .04)), (.65, (.55, .86, .18)), (.88, (.88, 1, .55)), (1, (1, 1, .9))]
def ramp(v, table): v = np.clip(v, 0, 1); return np.stack([np.interp(v, [t for t, _ in table], [c[i] for _, c in table]) for i in range(3)], -1).astype("f4")
def burst(cx, cy, r, seed, spikes=26, thin=.5):
    x, y = grid(cx, cy); a = np.arctan2(y, x); d = np.hypot(x, y)/(r*N); q = np.random.default_rng(seed); s = np.zeros((N, N), "f4")
    for _ in range(spikes): t = q.uniform(-math.pi, math.pi); w = q.uniform(.03, .10)*thin; l = q.uniform(.5, 1.25); da = np.abs((a-t+math.pi) % (2*math.pi)-math.pi); s = np.maximum(s, np.clip(1-da/(w*(1-np.clip(d/l, 0, 1)*.85)+1e-4), 0, 1)*np.clip(1-d/l, 0, 1)*1.5)
    return np.clip(s+np.exp(-(d/.30)**2)*1.2, 0, 1)
def streaks(cx, cy, seed, n=60, inner=.35, outer=1.1, w=.012):
    x, y = grid(cx, cy); a = np.arctan2(y, x); d = np.hypot(x, y)/N; q = np.random.default_rng(seed); s = np.zeros((N, N), "f4")
    for _ in range(n): t = q.uniform(-math.pi, math.pi); r0 = q.uniform(inner, .55); da = np.abs((a-t+math.pi) % (2*math.pi)-math.pi)*d; s = np.maximum(s, np.clip(1-da/(w*q.uniform(.4, 1.3)*np.clip((d-r0)*4, 0, 1)+1e-4), 0, 1)*(d > r0)*q.uniform(.3, 1))
    return s
def swoosh(pts, w, seed=1):
    """A brushed trail: a soft dark tail and a bright edge."""
    m = np.zeros((N, N), "f4"); p = np.array(pts, float)*N; t = np.linspace(0, 1, 90); u = np.linspace(0, 1, len(p)); x, y = np.interp(t, u, p[:, 0]), np.interp(t, u, p[:, 1])
    k = np.ones(13)/13; pad = lambda v: np.convolve(np.pad(v, 6, mode="edge"), k, "valid"); x, y = pad(x), pad(y)
    for i in range(89): cv2.line(m, (int(x[i]), int(y[i])), (int(x[i+1]), int(y[i+1])), float(t[i])**1.4, max(1, int(w*N*math.sin(math.pi*min(1, t[i]*.62+.12)))), cv2.LINE_AA)
    return cv2.GaussianBlur(m, (0, 0), 3)*(1+.35*noise(N, seed, 60))
def ghost(im, dx, dy, k, table, power):
    a = np.asarray(im.convert("RGBA").resize((N, N), Image.LANCZOS), "f4")/255; M = np.float32([[k, 0, (1-k)*N/2+dx*N], [0, k, (1-k)*N/2+dy*N]]); a = cv2.warpAffine(a, M, (N, N)); l = (a[..., :3].mean(-1)*.85+.12)*a[..., 3]; e = cv2.GaussianBlur(a[..., 3], (0, 0), 6); return ramp(np.clip(l*1.1, 0, 1), table)*(a[..., 3:]*power)+ramp(e*(1-a[..., 3])*1.4, table)*power*.5
# ---- one thing, one idea: the same hand as the items --------------------------------------------------------------------------
def fit(im, size, at=(.5, .5), turn=0):
    """The thing alone, turned, so large (share of the picture) and there."""
    im = im.convert("RGBA").rotate(turn, Image.BICUBIC, expand=True); im = im.crop(im.getbbox()); k = N*size/max(im.size); im = im.resize((int(im.width*k), int(im.height*k)), Image.LANCZOS); out = Image.new("RGBA", (N, N)); out.paste(im, (int(at[0]*N-im.width/2), int(at[1]*N-im.height/2))); return out
def picture(im, kind, seed, behind=None, over=None, size=256):
    import finish
    old = finish.ground
    if behind is not None: finish.ground = lambda *a, **k: screen(old(*a, **k), behind)
    try: return paint(im, kind, seed, size, fill=0, over=over)
    finally: finish.ground = old
def gauntlet(im):
    """Hundred Fists: the gauntlet, and the blow behind it."""
    s = sum(swoosh([(1.05, y), (.75, y), (.42, y)], w, i) for i, (y, w) in enumerate(((.24, .05), (.80, .06), (.52, .10)))); return picture(fit(im, .95, (.47, .5), 8), "ability", 11, ramp(np.clip(s, 0, 1)*.62, HOT)*.8)
def step(im):
    """A boot that is already somewhere else: two pale steps behind it."""
    a = np.asarray(im.convert("RGBA"), "f4")/255; a[..., :3] = np.clip(a[..., :3]**.62*1.12, 0, 1); im = fit(Image.fromarray((a*255).astype("u1")), .84, (.57, .5)); g = ghost(im, -.17, .0, 1, COLD, .60)+ghost(im, -.33, .0, 1, COLD, .34); return picture(im, "step", 3, np.clip(g, 0, 1))
def dragon(im):
    a = np.asarray(im.convert("RGBA"), "f4")/255; a[..., :3] = a[..., :3]**1.25*.92; return picture(fit(Image.fromarray((a*255).astype("u1")), 1.22, (.40, .50)), "ability", 21, ramp(burst(.62, .5, .6, 5, 14, .5)*.34, HOT)*.6)
def lic(c, al, seed, length=11):
    """Brush marks that follow the form: noise smeared along the edges of the picture."""
    g = cv2.GaussianBlur((c*al).mean(-1).astype("f4"), (0, 0), 5); gx, gy = cv2.Sobel(g, cv2.CV_32F, 1, 0, ksize=5), cv2.Sobel(g, cv2.CV_32F, 0, 1, ksize=5); jx, jy, jj = (cv2.GaussianBlur(v, (0, 0), 7) for v in (gx*gx, gy*gy, gx*gy)); a = .5*np.arctan2(2*jj, jx-jy)+math.pi/2; vx, vy = np.cos(a).astype("f4"), np.sin(a).astype("f4")
    n = cv2.GaussianBlur(np.random.default_rng(seed).normal(size=(N, N)).astype("f4"), (0, 0), 1.7); n /= n.std(); y, x = np.mgrid[0:N, 0:N].astype("f4"); out = np.zeros((N, N), "f4")
    for t in range(-length, length+1): out += cv2.remap(n, x+vx*t, y+vy*t, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
    return out/out.std()
def flow(c, s=5):
    """The way a brush would go: along the form, and where nothing is, all one way."""
    g=cv2.GaussianBlur(c.mean(-1).astype('f4'),(0,0),1.6); gx,gy=cv2.Sobel(g,cv2.CV_32F,1,0,ksize=3),cv2.Sobel(g,cv2.CV_32F,0,1,ksize=3); xx,yy,xy=(cv2.GaussianBlur(v,(0,0),s) for v in (gx*gx,gy*gy,gx*gy)); a=.5*np.arctan2(2*xy,xx-yy)+math.pi/2; e=np.clip(np.sqrt((xx-yy)**2+4*xy*xy)*4000,0,1); a2=-.75; return np.cos(a)*e+math.cos(a2)*(1-e)*np.sign(np.cos(a)*math.cos(a2)+np.sin(a)*math.sin(a2)+1e-6),np.sin(a)*e+math.sin(a2)*(1-e)*np.sign(np.cos(a)*math.cos(a2)+np.sin(a)*math.sin(a2)+1e-6)
def strokes(c,al,near,seed):
    """Real strokes, large ones first, small ones only where eyes and mouth are."""
    q=np.random.default_rng(seed); vx,vy=flow(c); out=cv2.GaussianBlur(c,(0,0),12); rel=np.zeros((N,N),'f4')
    for r,ln,thr,where in ((16,8,.0,None),(8,9,.03,None),(4.2,9,.04,None),(2.4,8,.05,None),(1.6,6,.025,near>.35),(1.,5,.02,near>.6)):
        ref=cv2.GaussianBlur(c,(0,0),max(.6,r*.42)); step=max(2,int(r*.8)); ys,xs=np.mgrid[0:N:step,0:N:step]; pts=np.stack([xs.ravel(),ys.ravel()],1); q.shuffle(pts); err=cv2.GaussianBlur(np.abs(out-ref).sum(-1),(0,0),r*.5)
        for x,y in pts:
            x+=q.integers(-step//2,step//2+1); y+=q.integers(-step//2,step//2+1); x=min(max(x,0),N-1); y=min(max(y,0),N-1)
            if err[y,x]<thr or (where is not None and not where[y,x]) : continue
            col=ref[y,x]; line=[]; 
            for d in (-1,1):
                px,py=float(x),float(y); part=[]; lx,ly=vx[y,x]*d,vy[y,x]*d
                for _ in range(ln):
                    i,j=int(py),int(px); wx,wy=vx[i,j],vy[i,j]
                    if wx*lx+wy*ly<0: wx,wy=-wx,-wy
                    px+=wx*r*.55; py+=wy*r*.55
                    if not(0<=px<N and 0<=py<N) or np.abs(ref[int(py),int(px)]-col).sum()>.20 or abs(al[int(py),int(px)]-al[y,x])>.5: break
                    part.append((px,py)); lx,ly=wx,wy
                line=part[::-1]+[(x,y)] if d==-1 else line+part
            j=1+q.normal()*.045; m=np.int32(np.round(np.array(line)*8)); 
            if len(m)<2: m=np.vstack([m,m+4])
            cv2.polylines(out,[m],False,tuple(float(v) for v in np.clip(col*j,0,1)),max(1,int(r*2*q.uniform(.7,1.05))),cv2.LINE_AA,3)
            cv2.polylines(rel,[m],False,float(q.uniform(-1,1)),max(1,int(r*1.6)),cv2.LINE_AA,3)
    return out,rel
def bend(a,moves):
    """The look of the face: small pulls. (x, y, dx, dy, how far), all shares of the picture."""
    y,x=np.mgrid[0:N,0:N].astype('f4'); mx,my=x.copy(),y.copy()
    for px,py,dx,dy,s in moves: g=np.exp(-((x-px*N)**2+(y-py*N)**2)/(2*(s*N)**2)); mx-=dx*N*g; my-=dy*N*g
    return cv2.remap(a,mx.astype('f4'),my.astype('f4'),cv2.INTER_CUBIC,borderMode=cv2.BORDER_REPLICATE)
def face(im, seed=1, zoom=None, size=512, colour=(58, 62, 74), eyes=(.5, .5), look=(), key=(-.6, -.5)):
    """A portrait in oil over our own render: a warm key from the upper left, cold shadow, hair in large masses, the look pulled a little sterner, and then real brush strokes."""
    im=im.convert('RGBA'); im=im.crop([int(v*im.width) for v in zoom]) if zoom else im; a=np.asarray(im.resize((N,N),Image.LANCZOS),'f4')/255; a=np.concatenate([a[...,:3]*a[...,3:],a[...,3:]],-1); a=np.clip(bend(a,look),0,1); al=a[...,3]
    c=np.clip(a[...,:3]/np.maximum(al[...,None],1e-3),0,1); x,y=grid(*eyes); near=np.exp(-(np.hypot(x,y*.9)/N/.19)**4)
    l=cv2.GaussianBlur(c.mean(-1),(0,0),2); wide=cv2.GaussianBlur(c.mean(-1),(0,0),40)
    # light: brighter where the key falls, the far side goes down into a cold dark
    side=np.clip(.5+(x*key[0]+y*key[1])/N*1.25,0,1); t=np.clip((c.mean(-1)-.10)/.55,0,1); t=t*t*(3-2*t); k=(.50+.66*t)*(.80+.38*side); c=c**.84*1.10*k[...,None]; m=c.max(-1,keepdims=True); c=c*np.where(m>.72,(.72+.26*np.tanh((m-.72)/.30))/np.maximum(m,1e-3),1); warm=np.clip((c[...,0]-c[...,2])/np.maximum(c[...,0],.02)*1.6-.55,0,1); cold=(np.clip(1.15-t*1.3,0,1)*(1-.95*warm))[...,None]; c=c*(np.array([.72,.88,1.30])*cold+np.array([1.10,1.0,.86])*(1-cold)); g=c.mean(-1,keepdims=True); c=np.clip((g+(c-g)*1.18)*(1+.13*near[...,None]),0,1)
    pre=np.concatenate([c*al[...,None],al[...,None]],-1); big=kuwahara(kuwahara(pre,5),4); n=near[...,None]; p=big*(1-n)+pre*n; al2=np.clip(p[...,3:],0,1); c=np.clip(p[...,:3]/np.maximum(al2,1e-3),0,1)
    d=np.hypot(*grid(.36,.30))/N; bg=np.array(colour,'f4')/255*(np.clip(1.25-d*1.7,.08,1.15)*(1+.18*noise(N,seed,170)))[...,None]; bg=bg*(1-.45*cv2.GaussianBlur(al,(0,0),12)[...,None]); whole=np.clip(bg*(1-al2)+c*al2,0,1).astype('f4')
    edge=np.clip(al-cv2.warpAffine(cv2.GaussianBlur(al,(0,0),2.5),np.float32([[1,0,-6],[0,1,4]]),(N,N),borderMode=cv2.BORDER_REPLICATE),0,1)[...,None]; whole=np.clip(whole+edge*np.array([.40,.60,.95],'f4')*.55,0,1).astype('f4')
    out,rel=strokes(whole,al,near,seed); relief=cv2.GaussianBlur(rel,(0,0),.7); hair=lic(whole,np.ones((N,N,1),'f4'),seed,14); out=out*(1+(.022*hair+.045*relief)*(1-.5*near))[...,None]
    out=np.clip(out+(out-cv2.GaussianBlur(out,(0,0),2.2))*.6,0,1); return Image.fromarray((out*255+.5).astype('u1')).resize((size,size),Image.LANCZOS)
FACES = dict(jinwoo=dict(seed=3, zoom=(.22, .17, .86, .81), colour=(150, 72, 40), eyes=(.655, .52), look=[(.62, .535, .004, .016, .03), (.69, .515, -.004, .010, .03), (.725, .80, .012, -.020, .03)]), braum=dict(seed=4, zoom=(.08, .20, .80, .92), colour=(58, 80, 120), eyes=(.50, .60), look=[(.44, .575, .004, .012, .035), (.58, .575, -.004, .012, .03)]), kite=dict(seed=5, zoom=(.10, .12, .86, .88), colour=(82, 100, 58), eyes=(.40, .56), look=[(.40, .525, .003, .010, .03), (.45, .53, -.003, .010, .03)]))
if __name__ == "__main__":      # python3 abilities.py <folder of heads from shoot.py> <folder of icons>: paints every head and the three moves of Jinwoo
    import sys
    from pathlib import Path
    for n, name, how in (("q0", "jinwoo_q", gauntlet), ("e0", "jinwoo_e", step), ("dragon", "jinwoo_r", dragon)): f = Path(sys.argv[1])/f"{n}.png"; f.exists() and how(Image.open(f)).save(Path(sys.argv[2])/f"{name}.png")
    for n, z in FACES.items(): f = Path(sys.argv[1])/f"{n}.png"; f.exists() and face(Image.open(f), **z).save(Path(sys.argv[2])/f"portrait-{n}.png")
