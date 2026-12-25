# MCKAY CARSCAN - El garage de atrás de las pantallas (ver LEEME.md). Copyright (c) 2026 PDC. GPL-3.0
import os; os.environ['OPENCV_IO_ENABLE_OPENEXR']='1'
import cv2,numpy as np
def leer(f):
    import OpenEXR
    with OpenEXR.File(f) as x:
        c=x.channels(); k=list(c)[0]; a=c[k].pixels
        if a.ndim==2: a=np.dstack([c[i].pixels for i in 'RGB'])
    return np.nan_to_num(a[...,2::-1]).astype(np.float32).copy()
def gb(x,s):
    k=max(1,int(s//5)); y=cv2.resize(x,None,fx=1/k,fy=1/k,interpolation=cv2.INTER_AREA) if k>1 else x
    return cv2.resize(cv2.GaussianBlur(y,(0,0),s/k),(x.shape[1],x.shape[0]))
def tono(l,exp=1.0,br=1.0):   # lineal a pantalla, con resplandor en las luces
    e=l.shape[1]/1044; h=np.minimum(l,6.0); b=np.maximum(h-.9,0)
    l=np.minimum(l,3.2)+br*(gb(b,2.2*e)*.30+gb(b,9*e)*.16+gb(b,34*e)*.10+gb(b,110*e)*.07)
    x=l*exp; x=(x*(2.51*x+.03))/(x*(2.43*x+.59)+.14)
    return np.clip(np.where(x<=.0031308,12.92*x,1.055*np.power(np.maximum(x,1e-6),1/2.4)-.055),0,1)
