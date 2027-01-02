import numpy as np, wave
R=44100; rng=np.random.default_rng(3)
T=lambda d:np.arange(int(d*R))/R
def env(t,a,k): return np.minimum(1,t/a)*np.exp(-t*k)
def lp(x,f):
    X=np.fft.rfft(x); q=np.fft.rfftfreq(len(x),1/R); return np.fft.irfft(X/(1+(q/f)**4),len(x))
def hp(x,f): return x-lp(x,f)
def save(n,x,peak=.8,loop=False):
    x=x/np.abs(x).max()*peak
    if not loop: k=int(.01*R); x[-k:]*=np.linspace(1,0,k)
    w=wave.open(n+'.wav','wb'); w.setparams((1 if x.ndim==1 else 2,2,R,0,'NONE','')); w.writeframes((x.T if x.ndim>1 else x).astype(np.float64).__mul__(32767).astype('<i2').tobytes()); w.close()
def put(o,x,at):
    i=int(at*R); n=min(len(x),len(o)-i); o[i:i+n]+=x[:n]
def note(f,d,k=4,h=(1,.5,.25,.12),a=.005): t=T(d); return sum(g*np.sin(2*np.pi*f*(i+1)*t)*np.exp(-t*k*(1+.5*i)) for i,g in enumerate(h))*np.minimum(1,t/a)
def bell(f,d,k=5): t=T(d); return sum(g*np.sin(2*np.pi*f*m*t)*np.exp(-t*k*(1+.3*m)) for m,g in((1,1),(2.76,.5),(5.4,.25),(8.9,.12)))*np.minimum(1,t/.002)
t=T(.13); save('Footstep',lp(rng.normal(size=len(t)),700)*env(t,.003,45)+.15*np.sin(2*np.pi*80*t)*env(t,.003,40),.5)
x=np.zeros(int(.35*R))
for _ in range(14): c=T(.05); put(x,hp(lp(rng.normal(size=len(c)),5200),500)*env(c,.001,rng.uniform(60,160))*rng.uniform(.3,1),rng.uniform(0,.22))
save('Rubble',x,.75)
x=np.zeros(int(.5*R)); put(x,note(220,.5,7),0); put(x,note(311,.4,7),.12); save('Suspicious',x,.5)
x=np.zeros(int(.9*R))
for i,f in enumerate((392,392,587)):
    t=T(.22 if i<2 else .55); s=sum(np.sin(2*np.pi*f*h*t)/h for h in range(1,9)); put(x,s*np.minimum(1,t/.01)*np.exp(-t*(6 if i<2 else 4)),i*.11)
save('Alert',x,.7)
x=np.zeros(int(1.5*R)); [put(x,bell(f,1.0,5),i*.08) for i,f in enumerate((659,784,988,1319,1568))]; save('Treasure',x,.65)
x=np.zeros(int(.7*R)); [put(x,bell(rng.uniform(2200,4200),.35,14)*rng.uniform(.4,1),i*.055) for i in range(7)]; save('Key',x,.5)
t=T(1.4); x=lp(rng.normal(size=len(t)),220)*np.minimum(1,t/.1)*np.minimum(1,(1.4-t)/.3)*3*(1+.4*np.sin(2*np.pi*11*t)); put(x,bell(310,.5,9)*2.2,0); put(x,lp(rng.normal(size=8000),300)*env(T(8000/R),.002,20)*9,1.1); save('Door',x,.75)
x=np.zeros(int(2.4*R)); [put(x,note(f,1.6,2.6),a) for f,a in((392,0),(494,.14),(587,.28),(784,.45),(392,.45),(494,.45))]; save('Win',x,.65)
x=np.zeros(int(1.7*R)); [put(x,note(f,1.1,3,(1,.7,.5,.35)),a) for f,a in((196,0),(185,.22),(147,.46),(73.5,.46))]; save('Caught',x,.75)
t=T(.07); save('Click',bell(900,.07,55)+.3*lp(rng.normal(size=len(t)),3000)*env(t,.001,90),.35)
# looping ambience: every drone fits a whole number of cycles, so the loop has no click
D=32; t=T(D); q=lambda f:round(f*D)/D
def ch(s):
    r=np.random.default_rng(s); o=np.zeros(len(t))
    for f,g in((55,.5),(55.25,.4),(82.5,.25),(110,.14),(130.9,.1)): o+=g*np.sin(2*np.pi*q(f)*t+r.uniform(0,6))*(1+.35*np.sin(2*np.pi*r.integers(1,4)/D*t+r.uniform(0,6)))
    n=np.fft.rfft(r.normal(size=len(t))); z=np.fft.rfftfreq(len(t),1/R); o+=18*np.fft.irfft(n*np.exp(-((z-260)/160)**2),len(t))*(1+.5*np.sin(2*np.pi*2/D*t))*.06
    return o
L,Rr=ch(1),ch(2)
def wrap(o,x,at):
    i=(int(at*R)+np.arange(len(x)))%len(o); np.add.at(o,i,x)
for at,f in((1,220),(4.2,261.6),(6.1,207.7),(11,220),(14.2,329.6),(16.3,311.1),(21,174.6),(24.1,220),(27,207.7)):
    n=note(f,4,1.3,(1,.3,.15,.05)); [wrap(o,n*g*.9**k,at+k*.42+d) for o,d,p in((L,0,1),(Rr,.19,.8)) for k,g in enumerate((.16*p,.08*p,.04*p))]
for _ in range(9):
    at,f=rng.uniform(0,D),rng.uniform(1100,2300); d=bell(f,.5,16); wrap(L,d*.05,at); wrap(Rr,d*.04,at+.25)
save('Ambience',np.stack([L,Rr]),.5,True)
