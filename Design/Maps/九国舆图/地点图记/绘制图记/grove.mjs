// 湖泽和林脊九枚识别章。在目标网格上勾出轮廓和纹样，前景轮廓深，左上方打光。
import {I, D, W, S, T, R, G, N, A, L, P, K, F} from './pen.mjs'

const round=Math.round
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
}
function gem(p,x,y,ramp,w=3,h=5){
    p.poly([x,y-h,x+w,y,x,y+h,x-w,y],ramp[2],I)
    p.poly([x,y-h+1,x,y+1,x-w+1,y],ramp[4])
}
function timber(p,x,y,bottom,ramp=W,r=3){
    p.rect(x-r,y,x+r,bottom,ramp[1],I)
    p.rect(x-r+1,y+1,x,bottom-1,ramp[3])
}
// 只保留两根横梁和承重立柱。
function rail(p,x1,y1,x2,y2,step=9){
    const dst=x2-x1,n=round(Math.abs(dst)/step)
    for(let i=0;i<=n;i++){
        const x=round(x1+dst*i/n), y=round(y1+(y2-y1)*i/n)
        p.line(x,y,x,y+7,D,3);p.line(x,y+1,x,y+6,G[3])
    }
    for(const d of [0,7]){
        p.line(x1,y1+d,x2,y2+d,I,3);p.line(x1,y1+d,x2,y2+d,S[4])
    }
}
function stone(p,x,y,w,h,r=N){
    p.poly([x-w,y,x-w+2,y-h+4,x-1,y-h,x+w-2,y-h+2,x+w,y-3,x+w-2,y,x,y+1],r[1],I)
    p.poly([x-w+2,y-2,x-w+3,y-h+4,x,y-h+1,x+2,y-h+3,x-1,y-2],r[3])
    p.path([x-w+3,y-h+4,x-1,y-h+1,x+w-3,y-h+3],r[4])
}
function leafFan(p,x,y,ramp=L){
    for(const d of [-1,1]){
        p.poly([x,y,x+2*d,y-6,x+7*d,y-8,x+5*d,y-3],ramp[2],D)
        p.line(x+d,y-2,x+5*d,y-6,ramp[4])
    }
}
function reeds(p,x,y,h){
    for(const [dx,dh,lean] of [[-3,6,-4],[2,0,1]]){
        const top=y-h+dh
        p.path([x+dx,y,x+dx+lean,top+4],L[0],3)
        p.line(x+dx-1,y,x+dx+lean-1,top+4,L[3])
        p.oval(x+dx+lean,top+3,2,5,W[2],D)
        p.line(x+dx+lean-1,top+1,x+dx+lean-1,top+4,W[4])
    }
    leafFan(p,x,y)
}
function foam(p,x,y,r=6){
    p.oval(x,y,r,3,A[3],A[1])
    p.oval(x-2,y-1,r-2,2,N[5])
}
function ripple(p,x,y,w){
    p.path([x,y,x+2,y+1,x+w-2,y+1,x+w,y],A[4])
    p.line(x+3,y+1,x+round(w*.61),y+1,N[5])
}
function crownCluster(p,x,y,s,ramp=L){
    const {oval}=p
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
    }
}
// 用屋面凹线收尖，横向逐排收口。外檐下留深色倒影。
function reedCanopy(p,cx,y,w,h,ramp=A){
    const {poly,path}=p
    const right=bow(cx,y,cx+5,y+h,cx+w,y+h-5)
    const left=bow(cx-w,y+h-5,cx-5,y+h,cx,y)
    const edge=bow(cx+w,y+h-5,cx,y+h+7,cx-w,y+h-5)
    poly([...right,...edge,...left],ramp[1],I,2)
    const mid=bow(cx,y+1,cx-1,y+round(h*.55),cx+7,y+h)
    poly([...mid,...bow(cx+7,y+h,cx-18,y+h+1,cx-w+2,y+h-5),...left],ramp[3])
    for(const d of [-1,1]){
        const seam=bow(cx,y+6,cx+2*d,y+h*.81,cx+d*w*.47,y+h-2)
        path(seam,ramp[d<0?2:0],1.5)
    }
    relief(p,edge,G,4)
    path(left,G[4],2);path(right,G[2],2)

    for(const d of [-1,1])path([cx+d*w,y+h-6,cx+d*(w+1),y+h-8],G[3],1.5)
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
        rail(p,cx+d*24,83,cx+d*51,77,9)
        rail(p,cx+d*14,83,cx+d*24,83,10)
    }
    // 带三角翼的鹭形风向标。
    p.line(64,12,64,44,I,4);p.line(63,15,63,44,G[4])
    p.path([47,26,81,21],I,3);p.line(47,26,81,21,G[3])
    poly([42,11,54,14,60,16,55,6,64,10,68,15,73,15,75,12,72,10,74,7,79,7,86,11,78,11,80,15,76,20,69,21,64,19,57,21,61,17,53,17],G[2],I)
    path([46,13,57,16,63,18,71,18,75,16],G[4],2)
    line(57,8,64,14,G[5]);p.dot(76,9,D)
    oval(64,23.5,2,2,G[3],D)
    // 同一条水平正脊分别接两侧檐角。后坡铺满曲檐下沿，再叠上中央攒尖顶。
    poly([10,59,18,49,43,31,85,31,110,49,118,59,111,62,64,66,17,62],A[2],I,2)
    poly([12,58,19,49,44,32,63,32,49,53,27,59],A[3])
    poly([65,32,84,32,109,49,116,58,101,60,79,53],A[1])
    for(const d of [-1,1]){
        line(cx+11*d,32,cx+34*d,58,A[d<0?2:0],1.5)
        line(cx+11*d-1,32,cx+34*d-1,58,A[d<0?4:2],1)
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
    for(const x of [52,76])timber(p,x,86,95,W,2)
    for(const x of [62,66])line(x,83,x,90,G[3],2)
    for(const x of [32,96]){
        line(x,63,x,70,G[2])
        oval(x,71,3,4,T[2],D)
        line(x-1,69,x-1,72,G[4],2)
    }
    // 扶手跟随踏步边线。
    p.steps(64,93,12,17,17,S)
    for(const side of [-1,1]){
        const top=64+12*side,bottom=64+17*side
        relief(p,[top,91,bottom,109],W,3)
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
        poly([x-w+1,y-2,x-w+4,y-14,x+1,y-h+2,x,y-2],G[3])
        path([x+1,y-h+5,x-w*.45,y-17,x-w*.62,y-2],G[4],2)
        path([x-w+3,y-14,x,y-12,x+w-2,y-14],W[0],4)
        path([x-w+3,y-15,x,y-13,x+w-2,y-15],T[3])
        path([x-w+2,y-8,x,y-6,x+w-2,y-8],W[0],2)
    }
    function hut(x,y,r,h){
        rect(x-r+3,y-26,x+r-4,y,W[2],I,2)
        p.arch(x,y-21,round(r*.42),y,W[0],I)
        for(const d of [-1,1])timber(p,x+d*(r-6),y-22,y+4,W,3)
        const peak=y-h
        poly([x-r-3,y-16,x-r,y-30,x-6,peak+10,x-3,peak,x+4,peak+1,x+7,peak+10,x+r,y-31,x+r+3,y-16,x+12,y-19,x,y-31,x-12,y-19],G[2],I,2)
        poly([x-r-2,y-18,x-r+1,y-29,x-5,peak+10,x-2,peak+3,x+2,peak+3,x,y-33,x-13,y-21],G[3])
        poly([x+4,peak+7,x+6,peak+12,x+r-1,y-30,x+r+1,y-18,x+r-5,y-20],G[1])
        for(const d of [-1,1]){
            line(x+d,peak+9,x+d*r*.35,y-26,G[d<0?2:1],1.5)
            path([x+3*d,peak+9,x+d*r*.64,y-31,x+d*r*.7,y-21],G[d<0?5:3],2)
        }
        // 收束处露出三根芦苇梢。
        for(const [dx,tx,ty] of [[-4,-9,-4],[-1,-2,-8],[3,8,-5]]){
            const strand=bow(x+dx*.55,peak+7,x+dx,peak,x+tx,peak+ty)
            path(strand,W[1],4)
            path(strand,G[3],2)
        }
        relief(p,[x-6,peak+7,x+5,peak+7],W,3)
        path([x-r,y-15,x-9,y-18,x,y-28,x+9,y-18,x+r,y-15],G[1],2)
    }
    bundle(91,57,16,40);bundle(29,65,14,45)
    hut(89,87,20,53);hut(49,90,26,75)
    bundle(18,97,10,49);bundle(108,94,10,46)
    for(const [x,y,j] of [[49,90,14],[89,87,11]]){
        p.arch(x,y-20,j-3,y-1,W[1],I,2)
        line(x,y-19,x,y-1,W[3],2)
        gem(p,x,y-14,G,3,4)
        path([x-j-2,y-18,x,y-30,x+j+2,y-18],W[0],3)
        path([x-j-2,y-20,x,y-32,x+j+2,y-20],W[5])
    }
    for(const [x,y,r] of [[49,42,13],[89,50,10]]){
        const q=bow(x-r,y,x,y+5,x+r,y)
        path(q,G[0],3);path(q,G[3])
        line(x-r+2,y+1,x-2,y+2,G[4])
    }
    for(const x of [29,53,92])timber(p,x,88,104,W,3)
    for(let k=0;k<4;k++)relief(p,[26,88+k*3,97,85+k*3],W,3)
    for(const x of [66,81])relief(p,[x,95,x+(x===66?8:12),113],W,4)
    for(let k=0;k<5;k++)relief(p,[62+k*2,97+k*4,84+k*3,96+k*4],W,3)
    reeds(p,17,107,23);reeds(p,107,103,19);reeds(p,37,111,26)
    ripple(p,43,114,21)
    for(const x of [27,93]){
        rect(x-3,85,x+3,98,W[2],I)
        p.oval(x,85,3,2,W[4],D)
    }
}
// 堤上果园、红瓦长廊和五条并列的白瀑。
function orchardWeir(p){
    const {rect,poly,oval,line,path}=p
    p.water(62,111,46,9)
    for(const [x,y,r] of [[23,37,14],[42,27,18],[65,32,20],[92,24,18],[106,42,12]]){
        crownCluster(p,x,y,r,L)
    }
    for(const [x,y] of [[23,32],[40,24],[55,30],[73,26],[93,20],[103,30]]){
        oval(x,y,4,4,R[3],I)
        line(x-2,y-2,x-1,y-2,R[5],1.5)
        path([x,y-4,x+2,y-7],W[0],1.5)
    }
    rect(14,47,111,92,S[2],I,2)
    // 六座石墩一直连到水面，五道瀑布从拱门前流出。
    for(const x of [15,34,53,72,91,110]){
        rect(x-4,82,x+4,106,S[2],I)
        rect(x-3,84,x,104,S[3])
    }
    for(const x of [24,43,62,81,100]){
        p.window(x,45,7,60,S,false)
        line(x-6,54,x+6,54,W[3],2)
        p.arch(x,64,8,89,W[0],I)
        p.arch(x,72,6,84,A[0],D)
        const d=round((x-65)/8)
        poly([x-5,78,x+5,78,x+8+d,106,x+d,115,x-10+d,110],A[3],A[0])
        path([x+3,79,x+4,91,x+6+d,108],A[2],3)
        path([x-3,78,x-4,91,x-8+d,108],N[5],4)
        path([x,80,x-1,92,x+d-3,103],A[5],2)
        line(x-5,78,x+4,78,N[5])
        foam(p,x+d-2,109,7);foam(p,x+d+3,113,6)
    }
    for(const x of [15,34,53,72,91,110])p.pillar(x,48,2,88,S)
    p.roof(62,35,40,53,10,T)
    line(16,43,107,43,T[4])
    poly([41,46,62,28,82,46],T[2],I,2)
    poly([49,45,62,34,75,45],S[4],D)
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
    poly([31,114,55,91,71,93,57,117],S[3])
    for(const [x,y,w] of [[39,113,17],[44,105,12],[50,98,15],[60,111,12]])line(x,y,x+w,y,S[1],1.5)
    // 挑梁顶和后部的秤砣仓。
    rect(60,36,107,89,W[2],I,2)
    rect(97,44,105,87,W[1])
    p.window(88,45,8,66,G,true)
    timber(p,105,40,88)
    poly([21,43,38,21,78,23,112,44,95,49,49,44],G[2],I,2)
    poly([39,23,64,23,82,43,52,39],G[3])
    relief(p,[36,23,79,22,113,43],W)
    relief(p,[64,40,95,46,111,44],W,3)
    poly([15,93,15,49,42,25,71,49,71,93,62,94,62,54,24,54,24,94],S[2],I,2)
    rect(22,49,64,90,I)
    for(const x of [19,66])timber(p,x,48,95,W,5)
    path([23,61,30,52,55,52,62,61],W[2],4)
    relief(p,[10,52,42,23,74,52],W,8)
    relief(p,[13,46,42,20,71,46],G,4)
    gem(p,42,37,G,5,7)
    for(const x of [19,66])rect(x-5,82,x+5,86,K[2],I)
    line(42,43,42,59,G[2],3)
    path([26,60,43,57,60,54],G[4],3)
    oval(43,57,4,4,G[2],W[1]);p.dot(42,56,G[5])
    // 左盘装货，右盘压砝码，系绳保持连贯。
    poly([25,78,26,74,29,71,28,69,32,69,31,71,34,74,35,78],S[3],D)
    oval(55,67,2,2,G[2],D)
    poly([51,74,52,69,58,69,59,74],G[2],D)
    for(const [x,y] of [[30,60],[55,56]]){
        path([x-9,y+18,x,y,x+9,y+18],G[3],2)
        poly([x-10,y+17,x+10,y+17,x+5,y+23,x-5,y+23],G[2],D)
        line(x-9,y+18,x+8,y+18,G[5],2)
    }
    // 一辆车的车轮靠在过秤棚侧墙。
    oval(92,85,21,21,W[1],I)
    p.wheel(88,85,20,G)

    for(const [x,y,r] of [[16,105,9],[27,111,7],[16,114,6],[102,110,9],[112,102,9],[95,116,6]])stone(p,x,y,r,r+3,K)
}
// 旧闸石院保留前倾木水轮，左右是有窗的绿瓦石闸楼。
function oldSluice(p){
    const {line,rect,path,poly,oval}=p
    p.water(66,106,50,15)
    for(const [x,h] of [[25,40],[102,23]]){
        rect(x-14,h+17,x+13,98,S[3],I,2)
        rect(x+6,h+20,x+13,95,S[1],W[0])
        p.arch(x-3,73,7,96,W[0],I)
        p.arch(x-3,83,5,99,A[2],A[1])
        line(x-5,89,x-7,101,A[5],2)
        p.window(x-4,h+21,5,h+34,S,true)
        p.roof(x,h+4,5,18,15,A)
        poly([x-17,h+18,x-1,h-4,x+17,h+18,x+4,h+14,x,h+17,x-4,h+14],A[2],I,2)
        path([x-14,h+14,x,h-2,x+8,h+10],A[4],2)
        foam(p,x-3,101,8)
    }
    rect(34,40,91,91,W[1],I)
    for(let y=48;y<91;y+=6)line(35,y,90,y,W[0],2)
    timber(p,38,42,96,W,4);timber(p,88,40,95,W,4)
    for(const [x,w] of [[47,6],[62,10],[78,7]]){
        poly([x-w,83,x+w,83,x+w+6,107,x-6,115,x-w-7,109],A[3],A[1])
        path([x-1,88,x,95,x-4,109],A[5],4)
        path([x+2,90,x+5,96,x+3,109],A[2],2)
        foam(p,x-1,111,w)
    }
    // 后缘、铲水斗和前缘分层。
    oval(69,51,35,35,K[1],I,2)
    oval(69,51,30,30,A[0],W[1],2)
    for(let j=0;j<10;j++){
        const a=2*Math.PI*j/10,x=62+Math.cos(a)*35,y=52+Math.sin(a)*35
        relief(p,[x,y,x+8,y-2],W,6)
    }
    // 径向八根粗木梁直接接到铜箍。留出深青色间隙和菱形轴芯。
    oval(61,52,35,35,A[0],I,2)
    for(let j=0;j<4;j++){
        const dx=Math.cos(Math.PI*j/4)*32,dy=Math.sin(Math.PI*j/4)*32
        line(61-dx,52-dy,61+dx,52+dy,I,7)
        line(61-dx,52-dy,61+dx,52+dy,W[3],5)
        line(60-dx,51-dy,60+dx,51+dy,W[4],1.5)
    }
    oval(61,52,32,32,null,I,8)
    oval(61,52,32,32,null,W[2],6)
    oval(61,52,30,30,null,G[3],2)
    oval(61,52,10,10,W[3],I,2)
    oval(61,52,7,7,G[3],D)
    gem(p,61,52,A,4,6)
    reeds(p,21,104,20);reeds(p,106,103,23)
    ripple(p,50,117,15)
}
// 守林王厅的支柱全部落在巨木的树根上。
function rootCourt(p){
    const {poly,oval,path,line}=p
    for(const [x,y] of [[18,97],[104,95],[89,102],[35,102]])p.bush(x,y,11)
    p.oval(63,100,50,13,L[0],I,2)
    p.oval(64,99,47,11,L[2])
    for(const [x,y,k] of [[18,41,42],[27,28,57],[46,20,55],[88,17,67],[109,34,84],[106,50,92]]){
        relief(p,bow(63,87,k,39,x,y),W,9)
    }
    poly([32,102,47,80,50,32,72,28,80,74,91,98,61,111],W[2],I,2)
    for(const [x,y,r] of [[26,46,16],[102,49,15],[36,28,19],[89,29,23],[65,26,22],[58,39,17],[18,55,10],[111,56,8]])crownCluster(p,x,y,r)
    // 根从树干向两侧拱出，在落地处收尖。
    for(const d of [-1,1]){
        const X=k=>63+d*k
        for(const [k,h,m,v] of [[53,99,32,83],[39,112,28,94],[16,117,8,101]]){
            const x=X(k)
            const top=bow(X(4),82,X(m+7),v,x,h)
            const base=bow(x,h+1,X(m-7),v+17,X(0),99)
            poly([...top,...base],W[2],I,1.5)
            path(bow(X(5),85,X(m+2),v+3,x-d*3,h-1),W[4],2)
        }
        p.bush(63+d*48,92,7,L)
        p.bush(63+d*34,107,5,L)
    }
    // 侧枝从树冠垂下，几枚铜色橡实藏在枝下。
    for(const [x,y,d] of [[31,34,-1],[74,25,1],[101,40,1]]){
        path(bow(x,y+1,x,y-4,x-7*d,y-8),W[1],2)
        poly([x,y-1,x+d*4,y-6,x+d*10,y-7,x+d*7,y-2],L[3],L[1])
        oval(x,y+4,3,4,G[2],D)
        oval(x,y+2,4,2,W[2],I)
    }
    // 顺干弧廊与双层叶脊。
    poly([20,64,62,47,108,62,99,84,61,92,27,84],W[0],I,2)
    for(const d of [-1,1]){
        for(const k of [16,32])p.window(63+d*k, k===16?66:62,6,k===16?82:78,W,true)
        for(const k of [8,24,40])timber(p,63+d*k,60,84,W,2)
    }
    rail(p,22,78,58,84);rail(p,68,84,104,78)
    for(let d of [-1,1]){
        const x=63+50*d
        const upper=bow(63,35,63+18*d,61,x,53)
        const lower=bow(x,53,63+29*d,78,63,61)
        poly([...upper,...lower],L[d<0?3:1],I,2)
        path(bow(63,39,63+18*d,67,63+43*d,57),L[d<0?2:3],2)
        relief(p,lower,G,3);path(upper,L[4])
    }
    p.arch(63,65,12,94,W[1],I,2)
    p.arch(63,70,8,91,G[2],I)
    p.arch(63,74,5,91,W[0],I)
    path([62,89,62,81,59,78],L[3],2)
    path([63,81,66,78],L[3],2);gem(p,63,78,G,2,3)
    poly([42,66,63,41,84,66,70,62,63,66,54,62],L[2],I,2)
    relief(p,[42,67,63,45,84,67],S,3)
    gem(p,63,57,G,4,8)
    p.steps(63,90,9,14,15,W)
    for(const d of [-1,1]){
        leafFan(p,63+21*d,99)
    }
}
// 岩溪只有一道陡拱。桥面在背风侧向下，廊柱站在拱梁上。
function ravineBridge(p){
    const {poly,path,line}=p
    p.water(63,110,43,10)
    for(const [x,y,h] of [[20,69,46],[39,60,47],[94,66,52],[107,73,40]])p.tree(x,y,h)
    poly([25,88,29,57,61,43,87,47,103,83,75,92,40,92],A[0],I)
    stone(p,25,104,19,45,N);stone(p,99,107,21,44,N)
    stone(p,18,89,12,27,K);stone(p,110,82,11,22,K)
    // 溪水先从桥洞的暗处流出，到岩槛处翻起一线白沫。
    poly([39,76,42,69,51,68,59,66,68,66,74,68,79,68,81,77],A[1])
    poly([37,77,43,72,49,73,57,70,76,70,79,73,82,77],A[2])
    poly([37,76,81,77,80,88,84,112,42,115,39,87],A[2],A[1])
    poly([42,76,79,77,77,83,84,109,39,109,43,88],A[3])
    path([43,76,53,77,65,76,77,77],A[4],2)
    for(const [x,d,y] of [[49,-4,80],[61,1,77],[71,5,82]]){
        poly([x-2,y,x+2,y+3,x+2,88,x+d+4,108,x+d-6,108,x-3,89],A[4])
        path([x-1,y+3,x-2,89,x+d-3,107],N[5],3)
        foam(p,x+d,108,8)
    }
    for(const [x,y,w,h] of [[35,110,13,21],[89,106,11,20],[21,111,12,14],[105,111,14,17],[78,114,9,11]])stone(p,x,y,w,h,N)
    poly([15,70,15,50,60,27,112,34,112,59,75,51,51,54],W[0],I,2)
    // 两端石台接住桥面，柱脚一直收进下弦。
    stone(p,110,77,9,22,K)
    stone(p,16,83,8,14,K)
    const deckY=x=>{
        const t=(x-15)/98
        return 73-80*t+65*t*t
    }
    for(const [x,y] of [[19,48],[34,39],[49,34],[64,30],[79,30],[94,31],[109,36]]){
        timber(p,x,y,round(deckY(x)),W,2)
    }
    // 三根相叠的曲梁有不同的曲率。
    relief(p,bow(21,89,60,8,106,75),W,8)
    relief(p,bow(15,73,65,33,112,58),W,5)
    path(bow(15,69,65,29,112,54),G[2],2)
    const front=bow(8,54,57,15,117,37)
    const ridge=bow(111,27,61,-6,18,40)
    poly([...front,...ridge],L[2],I,2)
    poly([...bow(10,52,39,30,65,30),65,16,...bow(65,16,43,19,19,41)],L[3])
    for(const k of [9,21,33,53,65]){
        const x=front[2*k],y=front[2*k+1]
        line(x+4,y-9,x,y-2,L[1],1.5)
    }
    relief(p,front,W,4)
    path(ridge,L[4],1.5)
    poly([50,33,69,14,88,29,70,27],L[1],I,2)
    relief(p,[48,35,69,14,89,31],G,3);gem(p,69,26,G,3,5)
    p.bush(15,83,8,L);p.bush(97,79,9,L)
    for(const [x,y] of [[21,108],[99,103],[82,115]])p.bush(x,y,6)
    ripple(p,46,115,25)
}
// 秋林的榨果工坊。整座屋架扣住中央螺杆和压板。
function ciderMill(p){
    const {poly,oval,rect,path,line}=p
    for(const [x,y,r,c] of [[24,49,14,R],[102,49,13,T],[38,34,19,T],[87,25,19,R],[65,30,15,T]]){
        timber(p,x,y,74,W,3);crownCluster(p,x,y,r,c)
    }
    poly([9,100,24,91,88,86,117,97,109,113,65,120,24,113],W[2],I)
    rect(16,55,104,93,W[2],I,2)
    poly([10,60,24,38,83,37,114,57,80,62,39,58],T[1],I,2)
    poly([13,57,25,40,83,40,108,54,79,55,39,55],T[3])
    for(const x of [26,95]){
        p.window(x,64,6,77,W,true)
        relief(p,[x-10,60,x+10,60],W,3)
    }
    rect(38,45,83,96,W[0],I)
    for(const x of [37,84]){
        timber(p,x,49,103,W,5)
    }
    poly([28,45,61,16,94,45],W[1],I,2)
    poly([31,44,61,18,61,44],W[2])
    relief(p,[25,47,61,15,97,47],T,7)
    relief(p,[32,46,89,46],W,5)
    // 山墙嵌入一枚苹果。
    oval(58,33,6,6,R[3],I);oval(64,33,6,6,R[3],I)
    oval(61,35,5,4,R[3]);line(56,30,58,29,R[5],2);path([54,32,55,31,57,30],F[5],2);path([64,37,67,35,68,32],R[1],2)
    path([61,30,60,25,64,22],D,2)
    path([61,26,65,26,68,24],L[0],3);path([61,25,66,25,68,23],L[4],2)
    rect(55,49,66,75,G[1],I)
    for(let i=0;i<4;i++)relief(p,[54,54+i*6,67,50+i*6],G,3)
    line(45,54,75,59,I,5);line(45,54,75,59,W[4],2)
    oval(60,95,21,10,T[1],I,2)
    rect(40,82,80,95,W[2],D)
    rect(42,84,53,96,W[3])
    for(const y of [87,95])relief(p,bow(40,y-2,60,y+5,80,y-2),K,3)
    oval(60,82,21,6,R[2],W[0],2)
    for(const x of [44,51,58,65,72]){oval(x,81,4,3,R[3],I);p.dot(x-1,80,F[4])}
    oval(60,76,18,5,W[1],I,2);oval(60,73,18,4,W[4],I)
    rect(54,71,66,75,G[2],D)
    for(const [x,y,w,h] of [[23,111,12,23],[98,109,12,26]]){
        oval(x,y,w,4,W[2],I)
        rect(x-w,y-h,x+w,y,W[2],I)
        rect(x-w+2,y-h,x-3,y-1,W[3])
        rect(x+w-5,y-h,x+w-1,y-1,W[1])
        for(let i of [4,h-4])path(bow(x-w,y-i,x,y+4-i,x+w,y-i),K[0],2)
        oval(x,y-h,w,4,W[0],I)
        for(const dx of [-5,0,5]){
            oval(x+dx,y-h-1,4,3,R[3],I);p.dot(x+dx-1,y-h-2,G[5])
        }
        oval(x,y-h-5,4,4,R[3],I);line(x-2,y-h-7,x,y-h-7,G[4]);leafFan(p,x+1,y-h-6)
    }
    // 木榨下方的斜槽避开左侧的果桶，果汁流入矮桶。
    poly([36,106,54,106,52,115,45,116,38,115],W[3],I)
    path(bow(38,112,45,115,52,112),K[0],1.5)
    oval(45,106,9,2.5,T[3],I)
    relief(p,[55,94,52,99,45,101],W,4)
    path([55,93,52,98,45,100,45,106],F[3],2)
}
// 百枝圣园的池岸与尖拱是同一对活木向两边生长的结果。
function springGarden(p){
    const {path,oval,poly,line}=p
    function flower(x,y,c){
        for(const [i,j] of [[0,-2],[2,0],[0,2],[-2,0]])oval(x+i,y+j,2,2,c[3],c[1])
        oval(x,y,2,2,G[4]);p.dot(x,y-1,N[5])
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
        p.bush(X(42),92,10,L);p.bush(X(34),101,11,L);p.bush(X(25),107,10,L)
        for(const [x,y,c] of [[43,92,P],[34,102,R],[24,106,P],[34,51,P],[24,33,T]])flower(X(x),y,c)
    }
    // 淡色芽形吊灯和四枚水面花瓣。
    gem(p,64,27,S,9,14);gem(p,64,27,A,5,9)
    line(64,39,64,54,G[2],2)
    gem(p,64,56,G,4,6)
    for(const d of [-1,1]){
        poly([64,88,64+d*14,83,64+d*11,90,64+d*4,92],L[3],I)
        poly([64,87,64+d*10,75,64+d*7,87],P[4],D)
    }
    gem(p,64,80,P,4,8)
    for(const d of [-1,1])leafFan(p,64+d*16,37,L)
    p.steps(64,104,8,17,15,S)
}

export default {
    'lakes-c1':watchHall, 'lakes-c2':reedVillage, 'lakes-c3':orchardWeir,
    'lakes-c4':weighStation, 'lakes-sanctuary':oldSluice, 'green-c1':rootCourt, 'green-c2':ravineBridge,
    'green-c3':ciderMill, 'green-sanctuary':springGarden,
}
