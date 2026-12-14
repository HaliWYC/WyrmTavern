// 湖泽和林脊九枚识别章。在目标网格上勾出轮廓和纹样，前景轮廓深，左上方打光。
import {I, D, W, S, T, R, G, B, N, A, L, P, K, F} from './pen.mjs'

const round=Math.round
// 装饰细笔用画布坐标。贝塞尔曲线在落笔时取整，脊梁内侧的阴线随弧度走向。
function inlay(p,x,y,a,b,u,v,c,width=1){
    p.fine.path(bow(x,y,a,b,u,v),c,width)
}
function stud(p,x,y,r=5,ramp=G){
    const {oval,path,dot}=p.fine
    oval(x,y,r,r,ramp[1],I,2)
    oval(x-1,y-1,r-1,r-1,ramp[3])
    path([x-r+1,y,x-2,y-r+1,x,y-r+1],ramp[5])
    dot(x-1,y-1,ramp[5])
}
function band(p,x,y,u,v,w,t){
    const {line,path}=p.fine
    const dx=u-x,dy=v-y,l=Math.hypot(dx,dy)
    if(l<10)return
    const a=dx/l,b=dy/l
    for(let j=0;j<l-4;j+=6){
        const px=x+j*a,py=y+j*b
        line(px-w*b,py+w*a,px+4*a+w*b,py+4*b-w*a,t[1],2)
        line(px-w*b+2*a,py+w*a+2*b,px+5*a+w*b,py+5*b-w*a,t[4])
    }
    path([x+w*b,y-w*a,u+w*b,v-w*a],t[5])
}
// 水柱下段的破浪线、飞沫和水脚。斜向由水口偏移量决定。
function spray(p,x,y,d,h){
    const {path,oval,line}=p.fine
    for(const [i,z,n] of [[-13,9,29],[-9,12,40],[1,0,29],[7,22,57],[13,7,70],[-3,63,84],[-15,46,92],[9,82,97]]){
        const end=y+n*h/100
        path([x+i,y+z*h/100,x+i+d*.18,y+(z+n)*h/200,x+i+d*n/100,end],i>5?A[4]:N[5],i===-9?3:2)
        line(x+i+d*n/100,end+3,x+i+d*n/100,end+6,A[5])
    }
    for(const [dx,dy] of [[-20,-12],[14,-15],[23,-8],[-13,-26],[20,-21]]){
        const X=x+d+dx,Y=y+h+dy
        oval(X,Y,2,3,A[4])
        line(X,Y-2,X,Y,A[5],2)
    }
}
function fruit(p,x,y,r){
    const {oval,line,path,poly}=p.fine
    oval(x,y,r,r,R[1],I,3)
    oval(x-1,y-2,r-2,r-2,R[3])
    oval(x-3,y-4,r*.56,r*.4,R[4])
    line(x-6,y-4,x-4,y-6,G[5],3)
    inlay(p,x+3,y+r-4,x+r-4,y+r-6,x+r-3,y+1,R[2],2)
    path([x-2,y-r+3,x+1,y-r+2,x+4,y-r+4],R[1],2)
    line(x+1,y-r+2,x+4,y-r-5,W[0],3)
    poly([x+2,y-r-3,x+6,y-r-9,x+14,y-r-10,x+10,y-r-4],L[3],D)
    line(x+3,y-r-3,x+11,y-r-8,L[5])
}
function bow(x,y,a,b,u,v) {
    const out=[]
    for(let i=0;i<=72;i++){
        const t=i/72,s=1-t
        out.push(s*s*x+2*s*t*a+t*t*u,s*s*y+2*s*t*b+t*t*v)
    }
    return out
}
function relief(p,points,ramp,width=5){
    p.path(points,I,width+2)
    p.path(points,ramp[1],width)
    p.path(points.map(n=>n-1),ramp[3],Math.max(1,width-2))
    if(width>3)p.path(points.map(n=>n-2),ramp[4])
    const {path}=p.fine
    const edge=round(width*1.2)
    path(points.map(n=>4*n+edge),ramp[0])
    path(points.map(n=>4*n-edge),ramp[4])
    if(width>=5){
        path(points.map(n=>4*n+1),ramp[2],2)
        path(points.map(n=>4*n-edge-1),ramp[4])
    }
}
function gem(p,x,y,ramp,w=3,h=5){
    p.poly([x,y-h,x+w,y,x,y+h,x-w,y],ramp[2],I)
    p.poly([x,y-h+1,x,y+1,x-w+1,y],ramp[4])
    p.dot(x-1,y-1,ramp[5])
    const a=x*4,b=y*4,u=w*4-3,v=h*4-3
    const {poly,line,path}=p.fine
    poly([a,b,a+u,b,a,b+v],ramp[1])
    poly([a,b,a-u,b,a,b+v],ramp[3])
    poly([a,b-v,a+u,b,a+u*.35,b-1],ramp[3])
    path([a-u+1,b-1,a,b-v+1,a,b+1],ramp[5],2)
    line(a+1,b+1,a+u-1,b+1,ramp[4])
    line(a,b+v-1,a+u-1,b,ramp[2])
    line(a-3,b-4,a-1,b-2,N[5],2)
}
function timber(p,x,y,bottom,ramp=W,r=3){
    p.rect(x-r,y,x+r,bottom,ramp[1],I)
    p.rect(x-r+1,y+1,x,bottom-1,ramp[3])
    p.line(x-r+1,y+2,x-r+1,bottom-3,ramp[4])
    const X=4*x,Y=4*y+12,V=4*bottom-12,f=p.fine
    if(V>Y+12){
        const h=(V-Y)*.57+Y
        f.path([X-3,Y,X-4,h-9,X-6,h,X-3,h+13,X-3,V],ramp[2],2)
        f.path([X+2,V,X+3,h+6,X+1,h-2,X+3,h-14,X+3,Y],ramp[2])
        if(r>2){
            f.oval(X-3,h,2,5,ramp[1]);f.line(X-3,h-4,X-3,h-2,ramp[4])
            f.line(X-4*r+3,Y,X-4*r+3,V,ramp[5])
            f.line(X+4*r-4,Y,X+4*r-4,V,ramp[0])
        }
    }
    for(const h of [y+3,bottom-3]){
        p.rect(x-r-1,h-1,x+r+1,h+1,ramp[2],I)
        p.line(x-r,h,x,h,ramp[4])
        f.line(X-4*r,4*h-2,X+4*r,4*h-2,ramp[3])
        f.line(X-4*r,4*h+2,X+4*r,4*h+2,ramp[0])
        stud(p,X+4*r-2,4*h,3)
    }
}
// 雕花栏杆，两端可不同高。
function rail(p,x1,y1,x2,y2,step=6){
    const dst=x2-x1,n=round(Math.abs(dst)/step)
    for(let i=0;i<=n;i++){
        const x=round(x1+dst*i/n), y=round(y1+(y2-y1)*i/n)
        p.line(x,y,x,y+7,D,3);p.line(x,y+1,x,y+6,G[3])
        p.fine.poly([x*4,y*4+6,x*4+7,y*4+14,x*4,y*4+22,x*4-7,y*4+14],G[2],W[0],2)
        p.fine.path([x*4-3,y*4+14,x*4,y*4+10,x*4,y*4+17],G[5])
        if(i<n){
            const u=x1+dst*(i+1)/n,v=y1+(y2-y1)*(i+1)/n
            p.fine.path([x*4+4,y*4+20,x*2+u*2,y*2+v*2+10,u*4-4,v*4+20],W[4],2)
        }
    }
    for(const d of [0,7]){
        p.line(x1,y1+d,x2,y2+d,I,3);p.line(x1,y1+d,x2,y2+d,S[4])
        p.fine.line(x1*4,4*(y1+d)-2,x2*4,4*(y2+d)-2,S[5])
        p.fine.line(x1*4,4*(y1+d)+3,x2*4,4*(y2+d)+3,S[2])
    }
}
function stone(p,x,y,w,h,r=N){
    p.poly([x-w,y,x-w+2,y-h+4,x-1,y-h,x+w-2,y-h+2,x+w,y-3,x+w-2,y,x,y+1],r[1],I)
    p.poly([x-w+2,y-2,x-w+3,y-h+4,x,y-h+1,x+2,y-h+3,x-1,y-2],r[3])
    p.path([x-w+3,y-h+4,x-1,y-h+1,x+w-3,y-h+3],r[4])
    p.line(x+3,y-h+4,x+2,y-3,r[2])
    const a=x*4,b=y*4,k=w*4,z=b-h*4,f=p.fine
    f.poly([a-k+12,z+18,a-1,z+6,a+6,z+11,a-10,z+13],r[4])
    f.line(a-k+13,z+14,a-4,z+3,r[5])
    f.path([a+3,z+6,a+k-13,z+13,a+k-9,b-13,a+k-15,b-11],r[2],2)
    f.poly([a-k+4,b-4,a-k+12,b-9,a-10,b-4,a+5,b-5,a+13,b-2,a+1,b+1],r[0])
    f.path([a-4,z+11,a-8,z+17,a-5,z+21,a-13,z+26],r[2])
    f.path([a+11,b-9,a+16,b-16,a+16,b-20],r[0])
    if(w>=11){
        f.poly([a+10,z+15,a+k-13,z+13,a+k-22,b-14,a+18,b-6],r[2])
        f.path([a+6,z+14,a+k-19,z+12,a+k-29,z+19,a+k-33,z+30],r[3],2)
        f.path([a-k+8,b-9,a-k+17,b-22,a-10,b-25,a-17,b-32],r[2],2)
        f.line(a-k+15,b-17,a-k+19,b-21,r[4])
    }
}
function leafFan(p,x,y,ramp=L){
    for(const d of [-1,1]){
        p.poly([x,y,x+2*d,y-6,x+7*d,y-8,x+5*d,y-3],ramp[2],D)
        p.line(x+d,y-2,x+5*d,y-6,ramp[4])
        const a=x*4,b=y*4,f=p.fine
        f.poly([a+4*d,b-6,a+23*d,b-27,a+17*d,b-14],ramp[1])
        for(let i=0;i<3;i++)f.path([a+d*(8+i*5),b-19-i*3,a+d*(8+i*5),b-13-i*5,a+d*(14+i*4),b-13-i*5],ramp[3])
        f.line(a+4*d,b-9,a+22*d,b-25,ramp[5])
    }
}
function reeds(p,x,y,h){
    for(const [dx,dh,lean] of [[-4,6,-4],[0,0,-1],[4,4,3]]){
        const top=y-h+dh
        p.path([x+dx,y,x+dx+lean,top+4],L[0],3)
        p.line(x+dx-1,y,x+dx+lean-1,top+4,L[3])
        p.oval(x+dx+lean,top+3,2,5,W[2],D)
        p.line(x+dx+lean-1,top,x+dx+lean-1,top+4,G[4])
        const a=(x+dx+lean)*4,b=top*4,f=p.fine
        f.line(a,b-6,a+lean,b-14,W[0],3)
        f.path([a+3,b-2,a+5,b+5,a+5,b+19,a+2,b+26],W[1],2)
        f.line(a-5,b+1,a-5,b+12,G[5])
        for(let i=0;i<4;i++)f.line(a-1,b+4+i*5,a+2,b+3+i*5,W[3])
        f.line(a+2,b+33,(x+dx)*4+2,4*y,L[2])
    }
    leafFan(p,x,y)
}
function foam(p,x,y,r=6){
    p.oval(x,y,r,3,A[3],A[1])
    p.oval(x-2,y-1,r-2,2,N[5])
    p.line(x,y-3,x+r-2,y-3,A[5]);p.dot(x+r-1,y-2,N[5])
    const a=x*4,b=y*4,f=p.fine
    for(const [u,v,k] of [[-9,-11,5],[-1,-10,7],[6,-8,4],[12,-6,5],[-12,4,4],[4,2,6]]){
        f.oval(a+u,b+v,k,k*.8,A[4])
        f.oval(a+u-1,b+v-2,k-1,k*.64,N[5])
    }
    f.line(a-4,b+8,a+10,b+8,A[2],2)
}
function ripple(p,x,y,w){
    p.path([x,y,x+2,y+1,x+w-2,y+1,x+w,y],A[4])
    p.line(x+3,y+1,x+round(w*.61),y+1,N[5])
    p.fine.line(x*4+9,y*4+8,x*4+w*3,y*4+8,A[1])
    p.fine.line(x*4+3,y*4-3,x*4+13,y*4-3,A[4])
    p.fine.line(x*4+w*3,y*4-2,x*4+w*3+8,y*4-2,N[5])
}
function crownCluster(p,x,y,s,ramp=L){
    const {oval,path,dot}=p
    const spots=[[-.68,.23,.54],[.7,.22,.53],[-.36,-.29,.65],[.31,-.32,.62],[0,.35,.68]]
    for(const [dx,dy,m] of spots){
        const a=x+round(dx*s),b=y+round(dy*s),u=round(m*s)
        oval(a,b,u,round(u*.85),ramp[0],I)
    }
    oval(x,y,s,round(s*.65),ramp[1])
    for(const [dx,dy,m] of spots){
        const a=x+round(dx*s),b=y+round(dy*s),u=round(m*s)
        oval(a,b-1,u-1,round(u*.85)-1,ramp[dy>0?2:3])
        oval(a-round(u*.25),b-round(u*.45),round(u*.66),round(u*.36),ramp[dy>0?3:4])

        dot(a-2,b-round(u*.65),ramp[5])
        // 树冠的锯齿叶簇，左右层叠，靠近背光面的叶芽逐渐转暗。
        const f=p.fine,X=a*4,Y=b*4-4,R=u*4,shade=dy>0?1:2
        for(const [xp,yp,d] of [[-.52,-.22,-1],[-.05,-.42,1],[.48,-.12,1],[-.24,.27,-1],[.18,.36,1]]){
            const h=round(X+xp*R),k=round(Y+yp*R),r=Math.min(17,round(R*.36))
            const tilt=((h*7+k*3)%11-5)*.085
            if(r<5)continue
            const level=yp<0?shade+1:shade
            for(const side of [-1,1]){
                const w=r*d*side,z=r*(side*tilt+.75)
                const a=h+w,b=Math.max(k-z,Y-u*3+6)
                f.poly([h,k+3,h+w*.2,k-z*.65,h+w*.6,b-1,a,b,a-2*d*side,k-z*.32,h+w*.68,k,h+w*.3,k+3],ramp[level])
                f.poly([h,k+1,h+w*.33,k-z*.65,h+w*.6,b-1,a,b,h+w*.45,k-z*.27],ramp[level+1])
                f.path([h+w*.14,k-z*.17,h+w*.38,k-z*.69,h+w*.6,b-1,a,b],ramp[level+2])
                f.path([h+2*d*side,k+3,h+w*.65,k+1,h+w*.86,k-z*.23],ramp[level-1])
            }
        }
    }
}
// 用屋面凹线收尖，横向逐排收口。外檐下留深色倒影。
function reedCanopy(p,cx,y,w,h,ramp=A){
    const {poly,path,line}=p
    const right=bow(cx,y,cx+5,y+h,cx+w,y+h-5)
    const left=bow(cx-w,y+h-5,cx-5,y+h,cx,y)
    const edge=bow(cx+w,y+h-5,cx,y+h+7,cx-w,y+h-5)
    poly([...right,...edge,...left],ramp[1],I,2)
    const mid=bow(cx,y+1,cx-1,y+round(h*.55),cx+7,y+h)
    poly([...mid,...bow(cx+7,y+h,cx-18,y+h+1,cx-w+2,y+h-5),...left],ramp[3])
    for(const d of [-1,1]){
        for(let k=1;k<=4;k++){
            const end=cx+d*round((w-4)*k/5)
            const foot=y+h-round(5*k*k/25)
            path(bow(cx,y+3,cx+d*round(k*.9),y+round(h*.75),end,foot),ramp[d<0?2:0])
            path(bow(cx-1,y+4,cx+d*round(k*.9)-1,y+round(h*.75),end-1,foot),ramp[d<0?4:2])
        }
    }
    for(const n of [.54,.77]){
        const u=round(w*n*n*.42),v=round(h*n)
        path(bow(cx-u,y+v-2,cx,y+v+3,cx+u,y+v-2),ramp[1])
        path(bow(cx-u,y+v-1,cx,y+v+4,cx+u,y+v-1),ramp[3])
    }
    // 合瓦在正脊处分岔，外侧逐行加宽。每片的左上方留一条浅釉。
    for(let row=0;row<5;row++){
        const z=[.39,.535,.68,.81,.92][row],span=[9,18,33,56,92][row]
        const v=4*(y+z*h),count=row*2+4
        for(let i=0;i<count;i++){
            const t=i/count*2-1,j=(i+1)/count*2-1
            const a=4*cx+span*t,u=4*cx+span*j,b=v-14*t*t,k=v-14*j*j
            const col=i<count/2?2:1
            inlay(p,a,b,(a+u)/2,(b+k)/2+5,u,k,ramp[col-1],2)
            inlay(p,a+1,b-2,(a+u)/2,(b+k)/2+1,u-1,k-2,ramp[col+2])
            p.fine.line(a,b,a-(t*6),b-6,ramp[col-1])
        }
    }
    relief(p,edge,G,4)
    path(left,G[4],2);path(right,G[2],2)
    for(let j=5;j<71;j+=4){
        const x=round(4*edge[2*j]),v=round(4*edge[2*j+1])
        p.fine.poly([x-5,v+2,x,v+9,x+6,v+2],G[3],W[0],2)
        p.fine.line(x-2,v+2,x,v+6,G[5])
    }
    p.fine.path(left.map(v=>v*4-3),G[5])
    p.fine.path(right.map(v=>v*4-3),G[4])
    path([cx-w,y+h-6,cx-w-1,y+h-9],I,2)
    path([cx+w,y+h-6,cx+w+1,y+h-9],I,2)
}
function watchHall(p){
    const {poly,path,oval,line}=p
    const cx=64
    p.water(cx,104,54,15)
    // 迎水的观鹭厅，两头收成短廊。廊下排桩承托回廊，长阶在正中落水。
    poly([12,78,116,78,115,94,81,102,47,102,13,94],W[1],I,1.5)
    for(const d of [-1,1]){
        for(const k of [13,30,46]){
            const x=cx+d*k,y=k===46?101:109
            timber(p,x,83,y,W,3);ripple(p,x-4,y,9)
        }
    }
    poly([13,56,115,56,115,86,87,93,41,93,13,86],W[2],I,2)
    for(const d of [-1,1]){
        poly([cx+d*24,61,cx+d*50,58,cx+d*50,85,cx+d*24,91],W[d<0?3:1])
        for(const k of [16,32,48])timber(p,cx+d*k,61,k===48?84:88,W,2.5)
        p.window(cx+d*24,66,6,84,S,true)
        p.window(cx+d*40,64,5,81,S,true)
        rail(p,cx+d*24,83,cx+d*51,77,6)
        rail(p,cx+d*14,83,cx+d*24,83,5)
    }
    // 带三角翼的鹭形风向标。
    p.line(64,12,64,44,I,4);p.line(63,15,63,44,G[4])
    p.path([47,26,81,21],I,3);p.line(47,26,81,21,G[3])
    poly([42,11,54,14,60,16,55,6,64,10,68,15,73,15,75,12,72,10,74,7,79,7,86,11,78,11,80,15,76,20,69,21,64,19,57,21,61,17,53,17],G[2],I)
    path([46,13,57,16,63,18,71,18,75,16],G[4],2)
    line(57,8,64,14,G[5]);p.dot(76,9,D)
    const f=p.fine
    f.path([174,48,218,59,236,67,249,67,259,72,288,69,303,59,304,50],G[4],2)
    for(let i=0;i<4;i++){
        f.path([185+11*i,52+3*i,205+10*i,64+2*i,212+10*i,61+3*i],G[1],2)
        f.line(187+11*i,51+3*i,204+10*i,61+2*i,G[5])
    }
    f.path([226,29,252,44,265,63,278,64],G[4],3)
    f.path([239,37,259,59,266,59],G[1])
    f.path([292,41,298,32,311,32,323,38],G[5],2)
    f.line(314,39,335,43,W[1])
    f.oval(305,37,3,3,I);f.dot(304,36,N[5])
    for(const x of [188,324])f.poly([x-6,131-x*.15,x,123-x*.15,x+6,131-x*.15,x,139-x*.15],G[3],D,2)
    stud(p,256,94,7)
    // 同一条水平正脊分别接两侧檐角。后坡铺满曲檐下沿，再叠上中央攒尖顶。
    poly([10,59,18,49,43,31,85,31,110,49,118,59,111,62,64,66,17,62],A[2],I,2)
    poly([12,58,19,49,44,32,63,32,49,53,27,59],A[3])
    poly([65,32,84,32,109,49,116,58,101,60,79,53],A[1])
    for(const d of [-1,1]){
        const x=k=>cx+d*k
        for(let j=1;j<=5;j++){
            const a=3.8*j,b=5+j*8.7
            line(x(a),32,x(b),58,A[d<0?2:0],1.25)
            line(x(a)-.75,33,x(b)-.75,58,A[d<0?4:3],.75)
        }
        for(let j=0;j<6;j++){
            const y=36+4*j,edge=25+5*j
            line(x(3),y,x(edge),y,A[d<0?2:0],.75)
            for(let k=0;k<3;k++){
                const a=edge-k*(5+j)
                line(x(a-3),y-.75,x(a-1),y-.75,A[d<0?4:2],.5)
            }
        }
    }
    relief(p,[10,58,18,49,43,31,85,31,110,49,118,58],G,3)
    reedCanopy(p,cx,28,54,36,A)
    // 门廊的轴线一直贯通屋脊、宝石、拱门和梯道。
    poly([47,84,64,69,81,84,81,97,47,97],W[1],I)
    p.arch(cx,73,8,95,G[1],I)
    p.arch(cx,78,6,95,W[0],D)
    relief(p,[45,85,64,68,83,85],G)
    gem(p,cx,76,A,3,4)
    p.arch(cx,80,5,92,W[0],W[3])
    f.arch(256,326,17,366,null,W[4],2)
    for(const x of [201,297]){
        f.rect(x,347,x+14,381,W[2],W[0],2)
        f.path([x+2,373,x+2,350,x+12,350],W[4],2)
        stud(p,x+7,357,3)
    }
    for(const x of [62,66])line(x,83,x,90,G[3],2)
    for(const x of [16,32,96,112]){
        const y=x===16||x===112?60:63
        p.line(x,y,x,y+6,G[2])
        oval(x,y+8,3,4,T[2],D);line(x-1,y+6,x-1,y+9,G[4],2)
        const a=x*4,b=y*4+32
        f.oval(a,b,9,13,T[3],G[1],2)
        f.oval(a-1,b-1,5,11,G[3])
        f.oval(a-3,b-2,3,7,G[5])
        for(let dy of [-11,10])f.rect(a-7,b+dy-2,a+7,b+dy+2,G[3],D,2)
        f.path([a,b+14,a,b+19,a-3,b+24,a+3,b+24,a,b+19],T[1],2)
        f.line(a,b+17,a,b+23,G[4])
    }
    // 以门中线放样踏步。两根木扶手都落在各自的梯边，根部与下端柱帽相连。
    p.steps(64,93,12,17,17,S)
    for(const side of [-1,1]){
        const top=64+12*side,bottom=64+17*side
        relief(p,[top,91,bottom,109],W,3)
        stud(p,top*4,364,5)
        stud(p,bottom*4,436,5,W)
    }
    reeds(p,18,105,21);reeds(p,110,110,24)
    ripple(p,71,114,17)
}
// 丰水苇村以相互交叠的草束做屋脊，门前有高低两级栈桥。
function reedVillage(p){
    const {path,line,poly,rect}=p
    p.water(64,105,49,14)
    function bundle(x,y,w,h){
        poly([x-w,y,x-w+3,y-14,x+1,y-h,x+w-2,y-14,x+w,y],G[1],I,2)
        for(let j=-w+1;j<w;j+=3){
            const end=y-h+Math.abs(j)
            path([x+round(j*.25),end,x+round(j*.5),y-14,x+j,y-2],G[j>1?2:4],2)
        }
        path([x-w+3,y-14,x,y-12,x+w-2,y-14],W[0],4)
        path([x-w+3,y-15,x,y-13,x+w-2,y-15],T[3])
        path([x-w+2,y-8,x,y-6,x+w-2,y-8],W[0],2)
        const f=p.fine,b=y*4,X=x*4
        for(let j=-w*4+6;j<w*4-3;j+=5){
            const top=b-h*4+Math.abs(j)+6
            f.path([X+j*.23,top,X+j*.5,b-65,X+j*.6,b-58],G[j<=0?3:1])
            f.line(X+j*.25-2,top+3,X+j*.48-2,b-67,G[j<=0?5:3])
            f.line(X+j*.83,b-20,X+j,b-7,G[j<=0?2:3],2)
        }
        for(const k of [27,53]){
            const u=w*4-(k===27?9:12)
            band(p,X-u,b-k-4,X,b-k+2,3,W)
            band(p,X,b-k+2,X+u,b-k-4,3,W)
            stud(p,X,b-k+1,4,W)
        }
    }
    function hut(x,y,r,h){
        rect(x-r+3,y-26,x+r-4,y,W[2],I,2)
        p.arch(x,y-21,round(r*.42),y,W[0],I)
        for(const d of [-1,1])timber(p,x+d*(r-6),y-22,y+4,W,3)
        const peak=y-h
        poly([x-r-3,y-16,x-r,y-30,x-6,peak+10,x-3,peak,x+4,peak+1,x+7,peak+10,x+r,y-31,x+r+3,y-16,x+12,y-19,x,y-31,x-12,y-19],G[2],I,2)
        for(let k=-r;k<=r;k+=3){
            const edge=y-18-Math.max(0,14-Math.abs(k))
            const top=peak+4+round(Math.abs(k)*.42)
            path([x+round(k*.22),top,x+round(k*.82),edge-13,x+k,edge],G[k>1?1:3],3)
            path([x+round(k*.22)-1,top+1,x+round(k*.82)-1,edge-13,x+k-1,edge-2],G[k>1?3:5])
        }
        // 束苇的头端散开，长短错落，避免交叠成三枚方向箭头。
        const tips=[[-5,-3,-9,-5],[-2,-1,-3,-8],[1,-2,3,-6],[4,0,9,-4]]
        for(const [dx,dy,tx,ty] of tips){
            const strand=bow(x+dx*.55,peak+7,x+dx,peak+dy,x+tx,peak+ty)
            path(strand,W[1],3)
            path(strand,G[3],2)
            p.fine.path(strand.map(q=>q*4-2),G[5],2)
        }
        relief(p,[x-6,peak+7,x+5,peak+7],W,3)
        const f=p.fine,X=x*4,Z=peak*4
        for(let k=-r*4;k<=r*4;k+=4){
            const top=Z+36+Math.abs(k)*.29
            const a=X+k,b=y*4-73-Math.max(0,56-Math.abs(k))
            const c=k%12===0?1:0
            f.path([X+k*.22,top,X+k*.82,b-52,a,b-4-k%7],G[k>2?c:2+c],1)
            f.path([X+k*.46+2,(top+b-52)/2,X+k*.82+2,b-52,a+2,b-10-k%5],G[k>2?3:5])
            f.line(a-3,b-18,a,b-3+Math.abs(k%5),G[k>2?2:4],2)
        }
        band(p,X-22,Z+25,X+21,Z+25,5,W)
        path([x-r,y-15,x-9,y-18,x,y-28,x+9,y-18,x+r,y-15],G[1],2)
    }
    bundle(91,57,16,40);bundle(29,65,14,45)
    hut(89,87,20,53);hut(49,90,26,75)
    bundle(18,97,10,49);bundle(108,94,10,46)
    for(const [x,y,j] of [[49,90,14],[89,87,11]]){
        p.arch(x,y-20,j-3,y-1,W[1],I,2)
        for(let k=-j+5;k<=j-5;k+=5)line(x+k,y-14,x+k,y-1,W[3],2)
        line(x-j+5,y-11,x+j-5,y-11,D,2)
        line(x-j+5,y-6,x+j-5,y-6,D,2)
        gem(p,x,y-14,G,3,4)
        path([x-j-2,y-18,x,y-30,x+j+2,y-18],W[0],3)
        path([x-j-2,y-20,x,y-32,x+j+2,y-20],W[5])
        const a=4*x,b=4*y,f=p.fine
        f.arch(a,b-76,4*(j-4),b-6,null,W[4],2)
        f.arch(a,b-73,4*(j-5),b-8,null,W[2],2)
        for(const d of [-1,1]){
            for(let v of [b-44,b-24]){
                f.line(a+d*5,v-2,a+d*(4*j-22),v-2,W[4])
                stud(p,a+d*(4*j-24),v,3)
            }
            stud(p,a+d*6,b-35,3)
            f.line(a+9*d,b-105,a+(4*j-3)*d,b-76,W[3],2)
        }
    }
    for(const [x,y,r] of [[49,39,11],[49,48,16],[89,50,11]]){
        const q=bow(x-r,y,x,y+5,x+r,y)
        path(q,G[0],3);path(q,G[3])
        line(x-r+2,y+1,x-2,y+2,G[4])
        for(let j=0;j<70;j+=5){
            const x=q[2*j]*4,y=q[2*j+1]*4
            p.fine.line(x,y+4,x+4,y-4,W[1],2)
            p.fine.line(x+2,y+4,x+6,y-4,G[5])
        }
    }
    for(const x of [29,53,92])timber(p,x,88,104,W,3)
    for(let k=0;k<4;k++)relief(p,[26,88+k*3,97,85+k*3],W,3)
    for(let k=0;k<4;k++){
        const v=351+k*12
        for(let a of [122,212,367])stud(p,a,v-(a-104)*.04,3,K)
        inlay(p,232,v-4,259,v-11,305,v-8,W[2])
        p.fine.line(144,v,178,v-2,W[4])
    }
    // 两根纵梁托住栈桥各块踏板。
    for(const x of [66,81])relief(p,[x,95,x+(x===66?8:12),113],W,4)
    for(let k=0;k<5;k++)relief(p,[62+k*2,97+k*4,84+k*3,96+k*4],W,3)
    for(let k=0;k<5;k++){
        const a=248+k*8,b=387+k*16,u=336+k*12
        stud(p,a+8,b-1,3,K);stud(p,u-8,b-4,3,K)
        inlay(p,a+15,b-2,a+32,b-6,u-15,b-4,W[4])
        p.fine.oval(a+35+k*8,b-3,7,2,W[2])
    }
    reeds(p,17,107,23);reeds(p,107,103,19);reeds(p,37,111,26)
    ripple(p,43,114,21)
    for(const x of [27,36,63,93]){
        const y=x<40?88:93
        p.rect(x-4,y-4,x+4,y+3,T[1],I)
        p.oval(x,y-4,4,2,G[3],D)
        line(x-3,y,x+2,y,G[3])
        line(x-2,y-2,x-2,y+2,G[4])
        p.fine.oval(x*4,y*4-17,12,5,G[2],G[5])
        p.fine.oval(x*4,y*4-17,7,3,W[1],G[3])
        band(p,x*4-12,y*4,x*4+12,y*4,3,W)
    }
}
// 堤上果园、红瓦长廊和五条并列的白瀑。
function orchardWeir(p){
    const {rect,poly,oval,line,path}=p
    p.water(62,111,46,9)
    for(const [x,y,r] of [[23,37,14],[42,27,18],[65,32,20],[92,24,18],[106,42,12]]){
        crownCluster(p,x,y,r,L)
        for(const [a,b] of [[-6,1],[6,-6],[3,6]]){
            fruit(p,4*(x+a),4*(y+b),12)
        }
    }
    rect(14,47,111,92,S[2],I,2)
    const f=p.fine
    // 石拱下方用错缝块石直抵水线。水束后画，遮住石墩根部。
    for(const x of [15,34,53,72,91,110]){
        rect(x-4,85,x+4,106,S[1],I)
        for(let y=89;y<106;y+=4){
            const dx=(y%8===1?1:-1)
            rect(x-3,y,x+2,y+3,S[2],S[0],.5)
            line(x+dx,y,x+dx,y+3,S[1],.5)
            line(x-3,y+.5,x+1,y+.5,S[4],.5)
        }
        rect(x-5,104,x+4,107,S[1],S[0])
        line(x-4,104,x+2,104,S[3])
    }
    for(let y=199;y<361;y+=17){
        f.line(60,y,439,y,S[1],2)
        f.line(60,y+2,439,y+2,S[3])
        for(let x=67+(y%2)*20;x<438;x+=39)f.line(x,y,x,y+16,S[1])
    }
    for(const x of [24,43,62,81,100]){
        p.window(x,45,7,60,S,false)
        line(x-6,54,x+6,54,W[3],2)
        const a=x*4
        f.arch(a,188,22,238,null,W[3],2)
        for(const i of [-1,1]){
            f.path([a+i*18,234,a+i*18,209,a+i*9,200,a+i*2,208,a+i*2,234],W[2],2)
            f.line(a+10*i,221,a+10*i,235,W[1],2)
            f.path([a+i*16,223,a+i*5,233,a+i*5,223,a+i*16,233],S[3])
        }
        for(let j=0;j<11;j++){
            const t=Math.PI*j/10
            const v=Math.cos(t),k=Math.sin(t)
            f.line(a+32*v,288-32*k,a+39*v,288-39*k,S[0],2)
            f.line(a+32*v+1,288-32*k+1,a+39*v+1,288-39*k+1,S[4])
        }
        p.arch(x,64,8,89,W[0],I)
        p.arch(x,72,6,84,A[0],D)
        f.arch(a,263,29,334,null,W[2],2)
        f.arch(a,277,25,335,null,W[1],3)
        f.path([a-21,301,a-19,284,a-11,278,a-5,277],W[3])
        const d=round((x-65)/8)
        poly([x-5,78,x+5,78,x+8+d,106,x+d,115,x-10+d,110],A[3],A[0])
        path([x+3,79,x+4,91,x+6+d,108],A[2],3)
        path([x-3,78,x-4,91,x-8+d,108],N[5],4)
        path([x,80,x-1,92,x+d-3,103],A[5],2)
        line(x-5,78,x+4,78,N[5])
        spray(p,a+3,315,4*d-4,119)
        inlay(p,a+15,321,a+17,389,a+4*d+27,417,A[4],2)
        inlay(p,a-15,326,a-17,393,a+4*d-32,422,A[4],2)
        foam(p,x+d-2,109,7);foam(p,x+d+3,113,6)
        gem(p,x,62,G,3,3)
        p.line(x-5,51,x-5,55,G[4],2)
        p.path([x+1,81,x+2,93,x+d+1,99],N[4])
        p.line(x+6+d,101,x+7+d,104,N[5],2)
    }
    for(const x of [15,34,53,72,91,110])p.pillar(x,48,2,88,S)
    for(const x of [16,35,55,76,90,111]){
        const y=x==16||x==111?42:33
        p.bush(x,y,7)
        fruit(p,x*4-8,y*4-12,13)
    }
    p.roof(62,35,40,53,10,T)
    for(let k=0;k<13;k++)line(24+6*k,36,19+7*k,42,T[1])
    line(16,43,107,43,T[4])
    poly([41,46,62,28,82,46],T[2],I,2)
    poly([49,45,62,34,75,45],S[4],D)
    f.path([176,180,248,119,318,180],T[4],3)
    f.path([190,178,248,130,306,178],T[1],2)
    for(const d of [-1,1]){
        f.poly([248+44*d,177,248+17*d,177,248+20*d,160],S[2])
        f.path([248+36*d,176,248+23*d,166,248+22*d,174],S[5],2)
    }
    for(let x=51;x<434;x+=10)if(Math.abs(x-248)>88)f.rect(x,181,x+5,186,T[3],T[1])
    gem(p,62,41,R,4,4)
    for(const d of [-1,1]){
        const x=d<0?13:111
        stone(p,x,100,7,14);stone(p,x-d*4,111,8,11)
        leafFan(p,x-d*2,94)
    }
}

// 圆砾丘。驿路穿过门廊，秤盘和系绳经过双重描边，缩小后留出负形。
function weighStation(p){
    const {line,poly,path,rect,oval}=p
    for(const [x,y,w,h] of [[90,94,18,80],[108,91,13,50],[23,96,14,41],[44,43,17,24],[65,50,15,39]])stone(p,x,y,w,h,K)
    poly([8,105,28,85,60,80,99,84,118,101,101,114,73,115,55,121,27,118],S[2],I)
    const f=p.fine
    f.path([76,439,114,465,218,474,291,453,385,451],S[3],3)
    f.line(173,465,217,468,S[1],2)
    for(let j=0;j<4;j++)for(let i=0;i<5;i++){
        const x=27+14*i+6*(j%2),y=95+j*6
        p.rect(x-5,y-2,x+5,y+1,S[(i+j)%3+1],S[0]);line(x-4,y-1,x+2,y-1,S[4])
        const a=x*4,b=y*4
        f.line(a-17,b+6,a+18,b+6,S[1],2)
        f.path([a+11,b-5,a+17,b-5,a+17,b+2],S[3])
        if((i+j)%2===1)f.path([a-8,b-7,a-4,b-4,a-6,b-2,a-2,b+1],S[1])
    }
    // 挑梁顶和后部的秤砣仓。
    rect(60,36,107,89,W[2],I,2)
    for(let y=43;y<86;y+=6)line(61,y,106,y,W[1])
    p.window(88,45,8,66,G,true)
    timber(p,105,40,88)
    poly([21,43,38,21,78,23,112,44,95,49,49,44],G[2],I,2)
    for(let i=0;i<15;i++)line(38+3*i,23,55+4*i,43,G[i%2===0?4:1])
    for(let j=0;j<4;j++){
        const x=227+j*20,y=105+j*17
        for(let i=0;i<6;i++){
            const a=x+i*16
            f.path([a,y,a+9,y+3,a+13,y+3,a+15,y],G[1],2)
            f.line(a+7,y+1,a+13,y+1,G[5])
        }
    }
    relief(p,[36,23,79,22,113,43],W)
    relief(p,[64,40,95,46,111,44],W,3)
    poly([15,93,15,49,42,25,71,49,71,93,62,94,62,54,24,54,24,94],S[2],I,2)
    rect(22,49,64,90,I)
    for(const x of [19,66])timber(p,x,48,95,W,5)
    path([23,61,30,52,55,52,62,61],W[2],4)
    relief(p,[10,52,42,23,74,52],W,8)
    relief(p,[13,46,42,20,71,46],G,4)
    f.path([108,190,168,139,230,190],W[1],2)
    f.path([118,188,168,146,220,188],S[4],2)
    for(const d of [-1,1]){
        for(const x of [29,40]){
            f.poly([168+d*x,171,168+d*(x+5),179,168+d*x,187,168+d*(x-5),179],W[2],W[0])
            f.line(168+d*x,175,168+d*x,180,G[4],2)
        }
        f.line(168+d*17,192,168+d*51,192,W[1],2)
        stud(p,168+d*81,152,5)
    }
    gem(p,42,37,G,5,7)
    for(const x of [18,65]){
        p.line(x-3,57,x-3,85,W[4])
        p.line(x+1,66,x+1,79,W[1])
        p.rect(x-5,82,x+5,86,K[2],I)
        p.line(x-4,83,x,83,N[3])
        p.dot(x+3,84,G[3])
    }
    line(42,43,42,59,G[2],3)
    path([26,60,43,57,60,54],G[4],3)
    oval(43,57,4,4,G[2],W[1]);p.dot(42,56,G[5])
    band(p,168,176,168,216,4,G)
    f.line(106,237,235,214,G[5],2)
    f.line(106,244,235,221,G[1],2)
    f.oval(172,228,14,14,null,G[4],2)
    stud(p,172,228,9)
    f.path([167,225,169,222,174,222],G[5],2)
    // 左盘载一袋待秤的货，右盘是黄铜砝码。秤梁向左偏。
    f.poly([102,310,104,295,111,288,116,284,112,277,127,277,123,284,134,291,139,306,136,312],S[2],W[0],3)
    f.path([106,304,108,295,117,288,125,290],S[4],4)
    f.path([124,288,132,297,132,308],S[1],3)
    f.line(113,284,126,284,W[1],3)
    f.oval(220,267,6,7,G[1],D,2)
    f.poly([204,297,210,274,230,274,236,297],G[2],D,3)
    f.path([209,289,213,277,225,277],G[4],3)
    f.line(229,280,232,292,G[1],3)
    for(const [x,y] of [[30,60],[55,56]]){
        path([x-9,y+18,x,y,x+9,y+18],G[3],2)
        poly([x-10,y+17,x+10,y+17,x+5,y+23,x-5,y+23],G[2],D)
        line(x-9,y+18,x+8,y+18,G[5],2)
        const a=4*x,b=4*y
        stud(p,a,b-2,7)
        for(const d of [-1,1]){
            f.line(a+d*2,b+9,a+30*d,b+66,G[1],2)
            for(let j=0;j<7;j++){
                const u=a+(5+4*j)*d,v=b+10+8*j
                f.oval(u,v,4,5,null,G[1])
                f.line(u-d*2,v-3,u-d*2,v,G[5],2)
            }
        }
        f.poly([a-27,b+77,a+23,b+77,a+15,b+88,a-16,b+88],G[1])
        f.poly([a-21,b+77,a+1,b+77,a-3,b+88,a-16,b+88],G[3])
        f.line(a-15,b+80,a-11,b+86,G[5],2)
        f.line(a-16,b+88,a+17,b+88,G[4],2)
        for(const dx of [-30,0,30])stud(p,a+dx,b+72,4)
    }
    // 一辆车的车轮靠在过秤棚侧墙。
    oval(92,85,21,21,W[1],I)
    p.wheel(88,85,20,G)
    oval(88,85,4,4,K[2],I);p.dot(87,83,N[4])
    f.oval(352,340,68,68,null,G[1],2)
    f.oval(352,340,77,77,null,G[4],2)
    for(let i=0;i<10;i++){
        const t=Math.PI*i/5,x=Math.cos(t),y=Math.sin(t)
        stud(p,352+73*x,340+73*y,4,K)
        f.line(352+x*23-y,340+y*23+x,352+x*65-y,340+y*65+x,G[4])
        f.line(352+x*23+y*3,340+y*23-x*3,352+x*54+y*3,340+y*54-x*3,G[1],2)
        f.line(352+x*66,340+y*66,352+x*61+y*6,340+y*61-x*6,G[2],3)
        f.line(352+x*66,340+y*66,352+x*61-y*6,340+y*61+x*6,G[2],3)
    }
    f.oval(352,340,13,13,null,K[4],2)
    stud(p,352,340,9,K)
    p.line(84,50,84,60,G[3],2)
    p.line(94,50,94,59,T[4])
    for(const [x,y,r] of [[16,105,9],[27,111,7],[16,114,6],[102,110,9],[112,102,9],[95,116,6]])stone(p,x,y,r,r+3,K)
}
// 旧闸石院保留前倾木水轮，左右是有窗的绿瓦石闸楼。
function oldSluice(p){
    const {line,rect,path,poly,oval}=p
    p.water(66,106,50,15)
    const f=p.fine
    ripple(p,76,115,16);ripple(p,22,110,12)
    ripple(p,91,108,12);ripple(p,35,115,9)
    for(const [x,h] of [[25,40],[102,23]]){
        rect(x-14,h+17,x+13,98,S[3],I,2)
        for(let k=h+23;k<95;k+=7)line(x-13,k,x+12,k,S[2])
        for(let k=h+23;k<95;k+=7){
            f.line(x*4-51,k*4+3,x*4+46,k*4+3,S[4])
            for(let j=-43+(k%2)*15;j<45;j+=29){
                f.line(4*x+j,k*4,4*x+j,k*4+25,S[2],2)
                f.line(4*x+j+2,k*4+4,4*x+j+2,k*4+13,S[5])
            }
        }
        rect(x+6,h+20,x+13,95,S[1],W[0])
        p.arch(x-3,73,7,96,W[0],I)
        p.arch(x-3,83,5,99,A[2],A[1])
        path([x-3,86,x-3,92,x-6,100],A[3],4)
        line(x-5,89,x-7,101,A[5],2)
        spray(p,x*4-9,343,-9,57)
        p.window(x-4,h+21,5,h+34,S,true)
        p.roof(x,h+4,5,18,15,A)
        poly([x-17,h+18,x-1,h-4,x+17,h+18,x+4,h+14,x,h+17,x-4,h+14],A[2],I,2)
        path([x-14,h+14,x,h-2,x+8,h+10],A[4],2)
        const a=4*x,b=h*4
        f.path([a-49,b+61,a,b+2,a+48,b+56],A[1],3)
        for(let i=0;i<3;i++){
            const u=14+i*11
            f.path([a-u,b+18+i*14,a,b+21+i*14,a+u,b+18+i*14],A[1],2)
            f.line(a-u,b+16+i*14,a-3,b+18+i*14,A[4])
        }
        f.path([a-52,b+50,a-3,b-5,a+34,b+38],A[5])
        f.arch(a-12,298,24,366,null,S[1],3)
        gem(p,x,h+10,G,3,4);foam(p,x-3,101,8)
    }
    rect(34,40,91,91,W[1],I)
    for(let y=48;y<91;y+=6)line(35,y,90,y,W[0],2)
    timber(p,38,42,96,W,4);timber(p,88,40,95,W,4)
    for(const [x,w] of [[47,6],[62,10],[78,7]]){
        poly([x-w,83,x+w,83,x+w+6,107,x-6,115,x-w-7,109],A[3],A[1])
        path([x-1,88,x,95,x-4,109],A[5],4)
        path([x+2,90,x+5,96,x+3,109],A[2],2)
        spray(p,x*4,353,-15,90)
        inlay(p,x*4-13,355,x*4-12,380,x*4-29,427,A[4],3)
        foam(p,x-1,111,w)
    }
    // 后缘、铲水斗和前缘分层。
    oval(69,51,35,35,K[1],I,2)
    oval(69,51,30,30,A[0],W[1],2)
    for(let j=0;j<16;j++){
        const angle=Math.PI*j/8,x=62+Math.cos(angle)*35,y=52+Math.sin(angle)*35
        relief(p,[x,y,x+8,y-2],W,6)
        const a=4*x,b=4*y
        f.line(a,b+6,a+32,b-2,W[0],2)
        f.line(a+1,b-6,a+30,b-13,W[5],2)
        f.path([a+24,b-16,a+27,b-6,a+31,b+2],K[1],5)
        f.line(a+23,b-15,a+25,b-6,K[4],2)
        stud(p,a+33,b-8,5,K)
    }
    oval(61,52,35,35,W[0],I,2)
    oval(61,52,31,31,A[0],G[2])
    // 内侧的轮槽与叶片隔一层，前沿镶铜，后沿只见反光。
    f.oval(244,208,135,135,null,W[2],3)
    f.oval(244,208,132,132,null,W[1],2)
    f.oval(244,208,116,116,null,W[4],2)
    f.oval(244,208,108,108,null,A[1],2)
    f.oval(244,208,96,96,null,K[1],5)
    f.oval(244,208,96,96,null,W[1],2)
    f.oval(244,208,60,60,null,W[1],4)
    f.oval(244,208,61,61,null,W[2],2)
    for(let j=0;j<12;j++){
        const t=Math.PI*j/6,x=Math.cos(t),y=Math.sin(t)
        f.path([244+x*114-y*12,208+y*114+x*12,244+x*99,208+y*99,244+x*114+y*12,208+y*114-x*12],W[1],5)
        f.path([244+x*114-y*11,207+y*114+x*11,244+x*99,207+y*99,244+x*114+y*11,207+y*114-x*11],W[3],2)
        for(let k=0;k<4;k++){
            const u=t+(k+1)*.105
            f.line(244+Math.cos(u)*128,208+Math.sin(u)*128,244+Math.cos(u)*133,208+Math.sin(u)*133,W[2],2)
        }
    }
    for(let j=0;j<6;j++){
        const dx=round(Math.cos(Math.PI*j/6)*30),dy=round(Math.sin(Math.PI*j/6)*30)
        relief(p,[61-dx,52-dy,61+dx,52+dy],W,4)
    }
    oval(61,52,30,30,null,G[2],3)
    oval(61,52,29,29,null,G[4])
    for(let j=0;j<12;j++){
        const dx=round(Math.cos(Math.PI*j/6)*32),dy=round(Math.sin(Math.PI*j/6)*32)
        oval(61+dx,52+dy,2,2,G[3],I);p.dot(60+dx,51+dy,G[5])
    }
    oval(61,52,21,21,null,W[3],2)
    oval(61,52,20,20,null,W[1])
    f.oval(244,208,87,87,null,W[4],2)
    f.oval(244,208,82,82,null,W[2])
    f.oval(244,208,125,125,null,W[1],2)
    f.oval(244,208,115,115,null,G[5])
    for(let j=0;j<12;j++){
        const a=Math.PI*j/6,x=Math.cos(a),y=Math.sin(a)
        stud(p,244+84*x,208+84*y,5,G)
        stud(p,244+128*x,208+128*y,8,G)
        f.line(244+x*48-y*4,208+y*48+x*4,244+x*75-y*4,208+y*75+x*4,W[1],2)
        f.line(244+x*47+y*4,208+y*47-x*4,244+x*72+y*4,208+y*72-x*4,W[4])
    }
    oval(61,52,10,10,W[3],I,2);oval(61,52,7,7,G[3],D)
    gem(p,61,52,A,4,6)
    f.oval(244,208,37,37,null,W[1],2)
    f.oval(244,208,25,25,null,G[4],2)
    for(let j=0;j<8;j++)stud(p,244+34*Math.cos(j*Math.PI/4),208+34*Math.sin(j*Math.PI/4),3,K)
    for(const d of [-1,1]){
        f.poly([244+18*d,208,244+21*d,202,244+24*d,208,244+21*d,214],G[1])
        f.line(244+21*d,205,244+21*d,208,G[5])
    }
    reeds(p,21,104,20);reeds(p,106,103,23)
    ripple(p,50,117,15)
    for(const x of [42,56,71,83]){
        line(x,91,x-1,101,N[5],2)
        line(x+4,95,x+2,105,A[2])
        p.dot(x+3,104,N[5])
    }
    for(const x of [24,102])line(x+7,69,x+7,84,S[4])
}
// 守林王厅的支柱全部落在巨木的树根上。
function rootCourt(p){
    const f=p.fine
    const {poly,oval,path,line}=p
    for(const [x,y] of [[18,97],[104,95],[89,102],[35,102]])p.bush(x,y,11)
    for(const [x,y,w,h] of [[25,105,16,15],[95,105,15,13],[49,109,14,15],[73,111,15,16]])stone(p,x,y,w,h,W)
    for(const [x,y,k] of [[18,41,42],[27,28,57],[46,20,55],[88,17,67],[109,34,84],[106,50,92]]){
        relief(p,bow(63,87,k,39,x,y),W,9)
    }
    poly([32,102,47,80,50,32,72,28,80,74,91,98,61,111],W[2],I,2)
    for(let j=0;j<5;j++)path(bow(44+j*9,90,48+j*9,62,45+j*7,33),W[1],2)
    for(const [x,y,r] of [[26,46,16],[102,49,15],[36,28,19],[89,29,23],[65,26,22],[58,39,17],[18,55,10],[111,56,8]])crownCluster(p,x,y,r)
    for(const [x,y,m,n,w] of [[10,99,30,100,9],[106,107,96,90,9],[118,91,92,78,7],[23,113,50,100,10],[86,116,66,104,8],[48,118,67,105,7]]){
        relief(p,[62,79,m,n,x,y],W,w)
        const a=x*4,b=y*4,u=4*m,v=4*n
        f.path([a,b-5,(u+a)/2-2,(v+b)/2-8,u,v-6,246,311],W[2],2)
        f.path([a+3,b-10,(u+a)/2,(v+b)/2-11,u,v-10,242,307],W[4],2)
        inlay(p,a,b+4,(u+a)/2+4,(v+b)/2+10,u,v+6,W[0],2)
        f.oval((a*2+u)/3,(b*2+v)/3,5,3,W[2],W[1])
        f.line((a*2+u)/3-2,(b*2+v)/3-2,(a*2+u)/3+1,(b*2+v)/3-2,W[4])
        p.bush(x<20?15:x>110?110:x,y-4,6,L)
    }
    // 侧枝从树冠垂下，几枚铜色橡实藏在枝下。
    for(const [x,y,d] of [[22,43,-1],[102,41,1],[37,32,1],[78,25,1],[56,21,-1]]){
        const a=4*x,b=4*y
        // 果梗接回枝条，橡叶沿一侧伸展。
        inlay(p,a,b+6,a+3*d,b-12,a-20*d,b-26,W[0],5)
        inlay(p,a-1,b+4,a+2*d,b-12,a-21*d,b-26,W[3],2)
        const tip=b-(x%3===0?17:22)
        f.poly([a-d,b-7,a+6*d,b-15,a+10*d,b-13,a+14*d,b-21,a+19*d,b-20,a+26*d,tip,a+22*d,b-11,a+16*d,b-11,a+15*d,b-6,a+8*d,b-5],L[2],L[0],2)
        f.path([a+3*d,b-10,a+10*d,b-11,a+16*d,b-17,a+22*d,tip+3],L[4],3)
        f.line(a+2*d,b-8,a+19*d,b-15,L[1],2)
        f.poly([a-10,b+8,a+10,b+8,a+9,b+20,a+4,b+25,a,b+27,a-7,b+23,a-10,b+17],G[2],W[0],3)
        f.poly([a+5,b+10,a+8,b+12,a+6,b+20,a,b+24,a+4,b+18],G[1])
        f.path([a-6,b+12,a-6,b+17,a-3,b+20],G[4],3)
        f.line(a-5,b+14,a-5,b+16,G[5],2)
        f.oval(a,b+8,12,6,W[2],W[0],2)
        f.path([a-9,b+7,a-4,b+4,a+4,b+4],W[4],2)
        f.path([a-6,b+8,a-3,b+11,a,b+8,a+3,b+11,a+6,b+8],W[1],2)
    }
    for(const [x,y] of [[37,52],[88,54]]){
        const s=x<63?-1:1
        relief(p,[x,y-3,63,39,x+2,y-10],W,3)
        inlay(p,4*x,4*y-13,4*x-8*s,4*y-17,4*x+6,4*y-33,L[1],4)
        inlay(p,4*x-1,4*y-14,4*x-8*s-2,4*y-18,4*x+5,4*y-33,L[3],2)
        leafFan(p,x,y-6)
    }
    for(const [x,y,t] of [[17,99,26],[26,112,31],[49,116,46],[83,115,78],[105,105,94]]){
        p.path(bow(x,y,t,89,62,84),W[1],3)
        p.path(bow(x,y-2,t,87,62,82),W[4],2)
        inlay(p,x*4-2,y*4-10,t*4-2,346,247,326,W[5],2)
        inlay(p,x*4+4,y*4-1,t*4+12,357,251,335,W[0],2)
        f.path([x*4+9,y*4-11,x*4+5,y*4-5,x*4-1,y*4-4],L[1],3)
    }
    // 顺干弧廊与双层叶脊。
    poly([20,64,62,47,108,62,99,84,61,92,27,84],W[0],I,2)
    for(const [x,y] of [[31,62],[47,66],[77,65],[93,62]]){
        p.window(x,y,6,y+16,W,true)
        timber(p,x-8,y-2,y+22,W,2)
    }
    rail(p,22,78,58,84);rail(p,68,84,104,78)
    for(let d of [-1,1]){
        const x=63+50*d
        const upper=bow(63,35,63+18*d,61,x,53)
        const lower=bow(x,53,63+29*d,78,63,61)
        poly([...upper,...lower],L[d<0?3:1],I,2)
        for(let j=1;j<6;j++)path(bow(63,39,63+j*4*d,62,63+j*8*d,63),L[1])
        // 房顶如展翅的两片橡叶，叶脉顺着双曲线伸出。
        const v=d<0?2:1
        for(let j=0;j<7;j++){
            const a=252+d*(36+j*17),b=194+j*14-j*j*1.25
            const u=252+d*(75+j*17),y=247+j*7-j*j*1.7
            inlay(p,a,b,a+14*d,y,u,y,L[v-1],3)
            inlay(p,a+2*d,b,a+16*d,y-5,u,y-4,L[v+1],2)
            inlay(p,a+1*d,b-2,a+18*d,y-10,u,y-8,L[v],2)
        }
        f.path(upper.map(n=>n*4+6),L[v+1],2)
        f.path(lower.map(n=>n*4-11),L[v-1],2)
        relief(p,lower,G,3);path(upper,L[4])
    }
    p.arch(63,65,12,94,W[1],I,2)
    p.arch(63,70,8,91,G[2],I)
    p.arch(63,74,5,91,W[0],I)
    path([62,89,62,81,59,78],L[3],2)
    path([63,81,66,78],L[3],2);gem(p,63,78,G,2,3)
    f.arch(252,272,41,365,null,W[3],3)
    f.arch(252,278,37,365,null,W[0],2)
    f.arch(252,286,28,364,null,G[4],2)
    f.line(247,327,247,357,L[4],2)
    for(const d of [-1,1]){
        for(let j=0;j<3;j++){
            const a=252+d*(36+j),b=314+j*17
            f.poly([a,b-5,a+4,b,a,b+5,a-4,b],G[2],W[0])
            f.line(a-1,b,a,b-3,G[5])
        }
        f.path([250,344,250+d*7,337,250+d*10,329],L[3],3)
        f.path([250+d*7,338,250+d*3,330,250+d*11,330],L[2],2)
    }
    poly([42,66,63,41,84,66,70,62,63,66,54,62],L[2],I,2)
    relief(p,[42,67,63,45,84,67],S,3)
    gem(p,63,57,G,4,8)
    for(let d of [-1,1]){
        f.path([252+d*27,234,252+d*42,238,252+d*29,225],L[4],2)
        f.path([252+d*18,244,252+d*36,245,252+d*32,242],L[1],2)
        stud(p,252+d*81,266,5,G)
    }
    p.steps(63,90,9,14,15,W)
    for(const d of [-1,1]){
        leafFan(p,63+21*d,99)
        p.path([63+28*d,95,63+36*d,98,63+40*d,98],W[1],2)
        p.path([63+12*d,103,63+18*d,109,63+22*d,110],W[3],2)
    }
}
// 岩溪只有一道陡拱。桥面在背风侧向下，廊柱站在拱梁上。
function ravineBridge(p){
    const f=p.fine
    const {poly,rect,path,line,oval}=p
    p.water(63,110,43,10)
    for(const [x,y,h] of [[20,69,46],[39,60,47],[94,66,52],[107,73,40]])p.tree(x,y,h)
    stone(p,25,104,19,45,N);stone(p,99,107,21,44,N)
    stone(p,18,89,12,27,K);stone(p,110,82,11,22,K)
    // 溪水先从桥洞的暗处流出，到岩槛处翻起一线白沫。
    poly([39,76,42,69,51,68,59,66,68,66,74,68,79,68,81,77],A[0],A[0])
    poly([37,77,43,72,49,73,57,70,76,70,79,73,82,77],A[1])
    f.path([177,280,195,278,213,279,231,274,254,273,278,275,299,274],A[1],3)
    f.line(260,292,289,292,A[2],3)
    inlay(p,155,306,188,291,234,292,A[2],4)
    inlay(p,209,300,265,290,315,301,A[2],3)
    f.line(183,299,199,297,A[3],2)
    f.line(267,299,283,300,A[3],2)
    poly([37,76,81,77,80,88,84,112,42,115,39,87],A[2],A[1])
    f.path([151,306,177,305,189,307,221,305,243,307,275,306,293,308,313,307,324,310],A[3],4)
    for(const [x,d] of [[46,-4],[54,1],[67,-1],[75,5]]){
        path([x,80,x+d,86,x+d+1,95,x+d+3,103],A[4],5)
        line(x-2,84,x+d-1,98,N[5],2)
        spray(p,4*x,324,4*d,110)
        inlay(p,4*x+10,340,4*x+9,382,4*x+4*d+13,418,A[3],3)
        foam(p,x+d,108,7)
    }
    for(const [x,y,w,h] of [[35,110,13,21],[89,106,11,20],[21,111,12,14],[105,111,14,17],[78,114,9,11]])stone(p,x,y,w,h,N)
    poly([15,70,15,50,60,27,112,34,112,59,75,51,51,54],W[0],I,2)
    // 两端石台接住桥面。柱脚一直收进下弦，梁下不留断头栏杆。
    stone(p,110,77,9,22,K)
    stone(p,16,83,8,14,K)
    const deckY=x=>{
        const t=(x-15)/98
        return 73-80*t+65*t*t
    }
    const railY=x=>round(4*deckY(x))-43
    for(const [x,y] of [[19,48],[30,40],[44,35],[57,31],[70,30],[85,31],[99,34],[110,38]]){
        path([x-5,y+3,x,y+9,x+(x===110?2:5),y+3],G[2],2)
        const a=x*4,z=y*4
        if(x<107){
            f.path([a+6,z+32,a+21,z+16,a+21,z+31,a+8,z+45],W[2],3)
            f.line(a+8,z+34,a+18,z+23,G[3],2)
        }
        f.path([a-4,z+26,a-17,z+14,a-17,z+34,a-7,z+42],W[2],3)
        f.line(a-13,z+22,a-13,z+32,G[3],2)
        if(x<107){
            const u=Math.min(110,x+15)
            f.line(a,railY(x),u*4,railY(u),W[2],6)
            f.line(a,railY(x)-3,u*4,railY(u)-3,W[4],2)
            for(let i=x+3;i<u;i+=3)f.line(i*4,railY(i),i*4,railY(i)+27,W[2],3)
        }
        timber(p,x,y,round(deckY(x)),W,2)
    }
    // 三根相叠的曲梁有不同的曲率。
    relief(p,bow(21,89,60,8,106,75),W,8)
    for(let j=0;j<18;j++){
        const t=j/17,s=1-t
        const x=4*(21*s*s+120*s*t+106*t*t),y=4*(89*s*s+16*s*t+75*t*t)
        const k=-1.7+t*3.3
        f.line(x-7*k,y+8,x+7*k,y-8,W[1],3)
        f.line(x-7*k+3,y+8,x+7*k+3,y-8,W[4],2)
        stud(p,x,y,5,K)
    }
    inlay(p,81,349,237,25,421,293,W[5],2)
    relief(p,bow(15,73,65,33,112,58),W,5)
    path(bow(15,69,65,29,112,54),G[2],2)
    inlay(p,60,274,260,114,448,214,G[4],2)
    inlay(p,60,299,260,139,448,239,W[0],2)
    inlay(p,60,293,260,133,448,233,W[2],3)
    for(let j=0;j<16;j++){
        const t=j/16,s=1-t
        const x=4*(15*s*s+130*s*t+112*t*t),y=4*(73*s*s+66*s*t+58*t*t)
        const b=-.76+t*1.25
        f.path([x-5,y-b*5,x,y+3,x+5,y+b*5],W[4],2)
        f.path([x-5,y-b*5+2,x,y+5,x+5,y+b*5+2],W[1])
    }
    const front=bow(8,54,57,15,117,37)
    const ridge=bow(111,27,61,-6,18,40)
    poly([...front,...ridge],L[2],I,2)
    for(let k=0;k<16;k++){
        const x=front[8*k],y=front[8*k+1]
        line(x+4,y-9,x,y-2,L[1]);line(x+3,y-10,x-1,y-2,L[3])
        const a=x*4,b=y*4
        if(k<2)continue
        for(let j=0;j<3;j++){
            const h=b-13-j*10,u=a+8+j*5,t=-.67+.058*k
            f.path([u,h,u+6,h+3+6*t,u+15,h+15*t],L[1],2)
            f.line(u+5,h+6*t,u+14,h+14*t-2,L[4])
        }
        f.line(a+4,b-7,a+19,b-37,L[2],2)
    }
    relief(p,front,W,4)
    path(ridge,L[4],2)
    poly([50,33,69,14,88,29,70,27],L[1],I,2)
    relief(p,[48,35,69,14,89,31],G,3);gem(p,69,26,G,3,5)
    f.path([218,128,276,72,334,116],L[3],2)
    for(let d of [-1,1]){
        f.poly([276+19*d,105,276+35*d,111,276+17*d,96],L[3],L[0])
        f.line(276+21*d,101,276+31*d,108,L[4])
    }
    p.bush(15,83,8,L);p.bush(97,79,9,L)
    for(const x of [33,48,63,78,93]){
        const y=round(deckY(x)+2)
        stud(p,x*4,y*4,9,G)
        f.poly([x*4-4,y*4+10,x*4+4,y*4+10,x*4+6,y*4+19,x*4,y*4+24,x*4-6,y*4+19],T[3],W[0],2)
        f.line(x*4-2,y*4+12,x*4-2,y*4+18,G[4],2)
    }
    for(const [x,y] of [[21,108],[31,101],[99,103],[82,115]]){
        p.bush(x,y,6);p.line(x-4,y-3,x-2,y-3,L[4])
    }
    ripple(p,46,115,25)
}
// 秋林的榨果工坊。整座屋架扣住中央螺杆和压板。
function ciderMill(p){
    const f=p.fine
    const {poly,oval,rect,path,line}=p
    for(const [x,y,r,c] of [[24,49,14,R],[102,49,13,T],[38,34,19,T],[87,25,19,R],[65,30,15,T]]){
        timber(p,x,y,74,W,3);crownCluster(p,x,y,r,c)
    }
    poly([9,100,24,91,88,86,117,97,109,113,65,120,24,113],W[2],I)
    for(let j=0;j<6;j++)line(24+j*11,98,45+j*11,112,W[3],2)
    for(let j=0;j<5;j++){
        const x=93+j*44
        f.path([x,401,x+45,432,x+64,441,x+77,452],W[1],2)
        f.line(x+9,403,x+37,421,W[4])
        f.line(x+47,435,x+69,453,W[3],2)
        stud(p,x+59,442,3,K)
    }
    rect(16,55,104,93,W[2],I,2)
    poly([10,60,24,38,83,37,114,57,80,62,39,58],T[1],I,2)
    for(let j=0;j<5;j++){
        path([12+j*3,57-j*4,38+j*2,57-j*4],T[3],2)
        path([85-j,58-j*4,111-5*j,56-j*4],T[3],2)
        const b=228-16*j
        for(let k=0;k<3;k++){
            const a=64+j*12+k*25
            f.path([a,b-3,a+5,b-12,a+23,b-12,a+18,b-3],T[1],2)
            f.line(a+6,b-10,a+18,b-10,T[4])
            const u=420-j*20-k*24
            f.path([u,b-12,u-5,b-22,u-20,b-21,u-15,b-11],T[1],2)
            f.line(u-5,b-17,u-14,b-17,T[4])
        }
    }
    for(const x of [26,95]){
        p.window(x,64,6,77,W,true)
        relief(p,[x-10,60,x+10,60],W,3)
    }
    rect(38,45,83,96,W[0],I)
    for(const x of [37,84]){
        timber(p,x,49,103,W,5)
        gem(p,x,60,G,3,4)
        const a=4*x
        f.path([a-9,229,a,217,a+9,229],W[4],2)
        f.path([a-9,252,a,263,a+9,252],W[1],2)
        f.line(a-12,265,a-12,308,W[5])
        f.line(a+11,271,a+10,308,W[0],2)
        stud(p,a,272,4,K)
    }
    poly([28,45,61,16,94,45],W[1],I,2)
    for(let j=0;j<9;j++)line(41+j*5,40,41+j*5,24+Math.abs(4-j)*4,W[2],3)
    relief(p,[25,47,61,15,97,47],T,7)
    relief(p,[32,46,89,46],W,5)
    for(let d of [-1,1]){
        f.path([244+131*d,189,244+65*d,134,244+65*d,170,244+104*d,170],W[3],2)
        for(let j=0;j<5;j++){
            const a=244+(12+j*25)*d,b=74+j*22
            f.line(a,b,a+11*d,b-12,T[1],3)
            f.line(a+2*d,b+2,a+13*d,b-10,T[4])
        }
        for(let j=0;j<5;j++)stud(p,244+d*(15+23*j),184,4,K)
    }
    // 山墙嵌入一枚苹果。
    oval(58,33,6,6,R[3],I);oval(64,33,6,6,R[3],I)
    oval(61,35,5,4,R[3]);line(56,30,58,29,R[5],2);path([54,32,55,31,57,30],F[5],2);path([64,37,67,35,68,32],R[1],2)
    path([61,30,60,25,64,22],D,2)
    path([61,26,65,26,68,24],L[0],3);path([61,25,66,25,68,23],L[4],2)
    f.poly([245,102,255,91,276,91,268,103,255,106],L[3],I,2)
    f.line(249,102,270,94,L[5],2)
    f.line(256,99,258,95,L[5])
    f.path([260,114,269,117,274,123],R[4],3)
    f.path([219,138,225,146,232,148],R[2],2)
    f.path([247,151,257,149,267,142],R[1],3)
    f.path([231,113,236,112,239,114],R[5],2)
    f.line(221,136,225,138,R[4],3)
    f.line(238,119,247,122,R[2],2)
    rect(55,49,66,75,G[1],I)
    for(let i=0;i<5;i++)relief(p,[54,54+i*5,67,50+i*5],G,3)
    for(let i=0;i<5;i++){
        const b=214+20*i
        f.line(218,b-2,262,b-15,G[5],2)
        f.line(218,b+6,266,b-9,G[1],3)
        f.line(246,b-2,265,b-8,G[2],2)
    }
    line(45,54,75,59,I,5);line(45,54,75,59,W[4],2)
    f.line(182,214,298,233,W[5],2)
    f.line(182,219,298,238,W[2],2)
    stud(p,178,216,10,W);stud(p,301,236,10,W)
    for(let j=0;j<3;j++){
        f.line(190+j*5,215,189+j*5,222,K[2],3)
        f.line(277+j*5,229,276+j*5,235,K[1],3)
    }
    f.rect(227,218,249,234,K[2],I,2)
    f.line(228,219,246,219,K[4])
    stud(p,238,226,6,G)
    oval(60,95,21,10,T[1],I,2)
    rect(40,82,80,95,W[2],D)
    for(let j=0;j<8;j++)line(43+j*5,85,43+j*5,97,W[j<4?4:1],2)
    for(const y of [87,95])relief(p,bow(40,y-2,60,y+5,80,y-2),K,3)
    for(let j=0;j<9;j++){
        const x=163+j*19,y=341+Math.sin(j*Math.PI/8)*13
        stud(p,x,y,4,K);stud(p,x,y+32,4,K)
        f.line(x+2,y+9,x+2,y+22,W[1],2)
        f.line(x+4,y+10,x+4,y+21,W[4])
    }
    inlay(p,175,391,240,415,307,391,T[0],2)
    inlay(p,186,401,240,420,295,401,T[3],2)
    oval(60,82,21,6,R[2],W[0],2)
    for(const x of [44,51,58,65,72])fruit(p,x*4,325,14)
    oval(60,76,18,5,W[1],I,2);oval(60,73,18,4,W[4],I)
    rect(54,71,66,75,G[2],D)
    f.oval(240,292,66,12,null,W[3],2)
    f.line(217,285,261,285,G[4],2)
    f.line(217,299,261,299,G[1],2)
    stud(p,222,292,4,K);stud(p,258,292,4,K)
    for(let i=0;i<8;i++){
        const x=186+i*15,y=304+Math.sin(Math.PI*i/7)*8
        f.line(x,y,x+1,y+8,W[3],2)
    }
    for(let d of [-1,1]){
        f.line(240+d*31,289,240+d*50,289,W[5])
        f.line(240+d*35,294,240+d*43,294,W[2])
    }
    for(const [x,y,w,h] of [[23,111,12,23],[98,109,12,26],[83,116,10,15]]){
        oval(x,y,w,4,W[2],I)
        rect(x-w,y-h,x+w,y,W[2],I)
        for(let j=-w+2;j<w;j+=4)line(x+j,y-h+1,x+j,y,W[j<1?4:1],2)
        for(let i of [4,h-4])path(bow(x-w,y-i,x,y+4-i,x+w,y-i),K[0],2)
        const a=x*4,b=y*4,u=w*4,v=b-h*4
        for(let j=0;j<5;j++){
            const k=a+(j-2)*u*.4
            f.line(k-1,v+19,k-1,b-7,W[1])
            inlay(p,k+3,v+22,k+1,(b+v)/2,k+4,b-12,W[3])
            if(j%2===0)f.oval(k-4,(v+b)/2+2,2,5,W[1],W[3])
        }
        for(const k of [b-16,v+16]){
            inlay(p,a-u,k-2,a,k+14,a+u,k-2,K[4],2)
            inlay(p,a-u,k+2,a,k+18,a+u,k+2,K[2],2)
            for(const n of [-1,0,1])stud(p,a+n*u*.72,k+(n===0?8:4),4,K)
        }
        oval(x,y-h,w,4,W[0],I)
        for(const dx of [-5,0,5]){
            fruit(p,(x+dx)*4,(y-h-1)*4,14)
        }
        fruit(p,x*4,(y-h-5)*4,16);leafFan(p,x+1,y-h-6)
    }
    // 斜槽从木榨下缘通到接汁桶，避开左侧装满果子的高桶。
    f.oval(181,457,31,8,W[1],I,4)
    f.poly([145,425,217,425,211,457,195,462,166,462,151,457],W[3],I,4)
    for(let i=-3;i<=3;i++){
        f.line(181+i*10,432,181+i*9,459,W[1],2)
        f.line(178+i*10,433,178+i*9,456,i<=0?W[5]:W[2],2)
    }
    for(const h of [437,451]){
        inlay(p,148,h,181,h+12,214,h,K[0],6)
        inlay(p,149,h-1,181,h+11,213,h-1,K[4],2)
        stud(p,171,h+5,3,K)
    }
    f.oval(181,425,36,9,W[1],I,3)
    f.oval(181,426,30,6,T[3],W[3],2)
    f.path([161,425,174,424,184,426,198,426],G[4],2)
    relief(p,[55,94,52,99,45,101],W,4)
    f.path([218,375,207,393,179,401],F[3],6)
    f.path([217,373,206,391,178,399],G[5],2)
    f.path([179,400,176,405,177,416],F[3],6)
    f.path([179,400,175,405,176,412],G[5],2)
    f.oval(177,422,3,4,G[4])
    f.line(176,421,176,423,G[5])
}
// 百枝圣园的池岸与尖拱是同一对活木向两边生长的结果。
function springGarden(p){
    const f=p.fine
    const {path,oval,poly,line}=p
    function flower(x,y,c){
        for(const [i,j] of [[0,-2],[2,0],[0,2],[-2,0]])oval(x+i,y+j,2,2,c[3],c[1])
        oval(x,y,2,2,G[4]);p.dot(x,y-1,N[5])
        const a=4*x,b=4*y
        for(let j=0;j<4;j++){
            const t=Math.PI*j/2,u=Math.cos(t),v=Math.sin(t)
            f.path([a+8*u-4*v,b+8*v+4*u,a+12*u-3*v,b+12*v+3*u,a+12*u+2*v,b+12*v-2*u],c[4],3)
            f.path([a+8*u+5*v,b+8*v-5*u,a+12*u+5*v,b+12*v-5*u],c[2],2)
            f.line(a+6*u,b+6*v,a+10*u,b+10*v,c[5])
            f.dot(a+4*u,b+4*v,G[2])
        }
        f.oval(a,b,5,5,G[3])
        f.oval(a-1,b-1,3,3,G[5])
        f.dot(a-1,b-2,N[5])
    }
    for(let d of [-1,1]){
        const x=64+37*d
        relief(p,bow(x,89,x+19*d,61,62+22*d,35),W,5)
        for(const [u,v,r] of [[20,32,13],[31,43,13],[45,50,10],[47,61,9],[44,76,11],[17,20,10]])
            crownCluster(p,64+d*u,v,r)
    }
    oval(64,94,49,22,W[1],I,2)
    oval(64,90,49,21,S[4],I,2)
    oval(64,89,42,17,S[2],D,2)
    p.water(64,88,37,14)
    path(bow(33,90,65,108,94,90),A[4],2)
    f.oval(256,353,98,27,null,A[3],2)
    f.oval(256,351,84,23,null,A[4],2)
    f.oval(256,356,74,18,null,A[1])
    inlay(p,153,384,255,427,358,384,A[5],2)
    inlay(p,128,298,256,267,384,298,S[4],3)
    for(const d of [-1,1]){
        f.path([256+92*d,365,256+107*d,364,256+116*d,360],A[4],2)
        f.path([256+70*d,379,256+64*d,382,256+44*d,383],A[5],2)
        f.line(256+64*d,326,256+78*d,326,A[4],2)
    }
    ripple(p,46,88,14);ripple(p,71,92,12)
    for(const d of [-1,1]){
        const X=n=>64+d*n
        // 控制点向外推，使拱肩保持开阔，尖顶在中央相接。
        relief(p,[X(36),91,X(37),67,...bow(X(37),67,X(38),39,64,9)],S,8)
        relief(p,bow(X(40),78,X(17),39,64,37),S,4)
        relief(p,[X(42),91,...bow(X(42),91,X(27),65,X(45),45)],S,4)
        relief(p,bow(X(33),88,X(22),77,X(17),80),S,3)
        relief(p,bow(X(31),85,X(53),100,X(9),111),S,5)
        path(bow(X(31),59,X(46),64,X(31),79),L[3],3)
        // 树皮沿着两层拱肩流向池岸。藤茎缠过木拱，再在下端长出小芽。
        const a=256+148*d
        inlay(p,a,268,a+6*d,155,256,36,W[3],3)
        inlay(p,a-5*d,268,a+d,156,254,37,S[4],2)
        inlay(p,a+9*d,256,a+12*d,155,262,39,S[2],3)
        inlay(p,a-10*d,263,a-4*d,158,251,43,S[5],2)
        inlay(p,a+9*d,308,256+68*d,157,256,149,W[3],2)
        inlay(p,a+5*d,304,256+65*d,154,256,146,S[5],2)
        inlay(p,a+20*d,364,256+109*d,259,256+180*d,180,S[2],2)
        inlay(p,a-10*d,343,256+218*d,401,256+43*d,444,S[4],2)
        inlay(p,a-22*d,236,a+34*d,256,a-25*d,317,L[1],3)
        inlay(p,a-26*d,235,a+31*d,256,a-27*d,315,L[4],2)
        for(const [b,c,side] of [[32,234,1],[39,274,-1],[34,304,1],[16,79,-1],[27,136,1],[41,226,1]]){
            const x=256+b*4*d,u=side*d
            f.poly([x,c,x+6*u,c-11,x+17*u,c-16,x+14*u,c-5,x+8*u,c],L[3],L[0],2)
            f.poly([x+2*u,c-2,x+8*u,c-10,x+15*u,c-14],L[4])
            f.line(x+3*u,c-3,x+12*u,c-11,L[5])
        }
        p.bush(X(42),92,10,L);p.bush(X(34),101,11,L);p.bush(X(25),107,10,L)
        for(const [x,y,c] of [[45,90,P],[35,94,R],[38,105,P],[22,105,R],[30,110,P],[35,52,P],[28,36,T],[18,29,P]])flower(X(x),y,c)
        for(const u of [9,14,20]){
            line(X(u),37+round(u*.64),X(u),45+round(u*.9),L[1])
            p.dot(X(u),46+round(u*.9),G[5])
            const x=4*X(u),v=4*(46+round(u*.9))
            f.line(x-1,4*(37+round(u*.64)),x-1,v-3,L[3])
            f.poly([x-4,v-6,x+4,v-6,x+6,v+1,x,v+8,x-6,v+1],A[2],L[0],2)
            f.path([x-4,v-1,x-1,v-4,x,v+4],A[5],2)
            f.line(x-3,v-8,x+3,v-8,G[3],2)
            f.line(x-1,v+8,x-1,v+10,G[5],2)
        }
    }
    // 淡色芽形吊灯和四枚水面花瓣。
    gem(p,64,27,S,9,14);gem(p,64,27,L,6,10);gem(p,64,27,A,3,6)
    line(64,39,64,54,G[2],2)
    band(p,256,158,256,200,3,G)
    f.oval(256,196,8,5,G[3],G[0],2)
    f.line(252,194,258,194,G[5])
    gem(p,64,56,G,4,6)
    for(let d of [-1,1]){
        f.path([256+5*d,200,256+22*d,221,256+18*d,234,256+4*d,245],G[1],3)
        f.line(256+5*d,201,256+21*d,221,G[4])
    }
    stud(p,256,251,4,A)
    f.line(256,257,256,263,G[4],2)
    for(const d of [-1,1]){
        poly([64,88,64+d*14,83,64+d*11,90,64+d*4,92],L[3],I)
        poly([64,87,64+d*10,75,64+d*7,87],P[4],D)
        f.poly([256,348,256+12*d,330,256+37*d,304,256+31*d,331,256+21*d,342],P[3])
        f.poly([256+14*d,330,256+35*d,306,256+26*d,332,256+10*d,346],P[4])
        inlay(p,256+10*d,341,256+26*d,326,256+36*d,306,P[5],3)
        inlay(p,256+11*d,346,256+23*d,341,256+29*d,328,P[2],2)
        f.poly([256+7*d,354,256+50*d,336,256+37*d,353,256+16*d,363],L[2])
        inlay(p,256+7*d,352,256+31*d,344,256+51*d,336,L[4],3)
        for(let j=0;j<3;j++){
            const x=256+d*(17+j*10)
            f.line(x,351-j*4,x+4*d,356-j*4,L[3],2)
        }
    }
    gem(p,64,80,P,4,8)
    f.poly([256,299,264,324,258,343,256,327],P[3])
    f.path([250,330,253,304,255,298,255,325],P[5],2)
    f.oval(256,351,7,4,G[3],P[0],2)
    f.oval(255,349,4,2,G[5])
    f.line(237,378,275,378,A[4],2)
    f.line(246,382,260,382,A[5],2)
    f.line(256,388,269,388,A[3],2)
    for(const d of [-1,1]){
        const x=64+35*d
        path([x,89,x+d*3,79,x+d*1,70],W[3],2)
        path([64+d*6,12,64+d*14,25,64+d*16,35],L[2],2)
        leafFan(p,64+d*16,37,L)
        line(64+d*29,44,64+d*28,52,L[2],2)
    }
    p.steps(64,104,8,17,15,S)
}

export default {
    'lakes-c1':watchHall, 'lakes-c2':reedVillage, 'lakes-c3':orchardWeir,
    'lakes-c4':weighStation, 'lakes-sanctuary':oldSluice, 'green-c1':rootCourt, 'green-c2':ravineBridge,
    'green-c3':ciderMill, 'green-sanctuary':springGarden,
}
