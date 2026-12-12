using System;
using System.Windows;
using System.Windows.Media;

namespace Gudao {
internal enum Mood { Grin, Wink, Love, Stars, Peek, Wow, Doze, Pout, Cat, Dizzy, Shades, Tease, Sing, Shy, Laugh, Cry }

internal sealed partial class Machine {
    // LED artwork is drawn around the centre of the 228 x 58 display.
    static readonly Brush rose=B("#FF94AA"),gold=B("#FFE182"),ice=B("#78D7FF"),ink=B("#101D29");
    static readonly Geometry arc=Shape("M-12,4 Q0,-15 12,4");
    static readonly Geometry closed=Shape("M-12,0 Q0,10 12,0");
    static readonly Geometry happy=Shape("M-14,5 C-9,18 9,18 14,5");
    static readonly Geometry open=Shape("M-15,2 H15 Q14,18 0,18 Q-14,18 -15,2 Z");
    static readonly Geometry heart=Shape("M0,14 C-30,-4 -11,-21 0,-9 C11,-21 30,-4 0,14 Z");
    static readonly Geometry star=Shape("M0,-17 L5,-6 17,-5 8,3 11,15 0,9 -11,15 -8,3 -17,-5 -5,-6 Z");
    static readonly Geometry spark=Shape("M0,-13 Q2,-2 11,0 Q2,2 0,13 Q-2,2 -11,0 Q-2,-2 0,-13 Z");
    static readonly Geometry blush=Shape("M-7,3 L-4,-3 M2,3 L5,-3");
    static readonly Geometry curl=Shape("M-10,11 C-24,-3 -8,-20 6,-13 C21,-6 13,13 1,11 C-10,10 -11,-5 -2,-5 Q4,-6 4,1");
    static readonly Geometry glasses=Shape("M-66,-12 H-8 L-12,2 Q-15,12 -33,12 H-43 Q-59,12 -61,2 Z M8,-12 H66 L61,2 Q59,12 43,12 H33 Q15,12 12,2 Z");
    static readonly Geometry note=Shape("M-8,7 V-10 L10,-14 V3");
    static readonly Geometry paw=Shape("M-18,5 Q-12,20 0,6 Q12,20 18,5");
    static readonly Geometry whiskers=Shape("M-76,1 L-58,5 M-73,16 L-59,12 M76,1 L58,5 M73,16 L59,12");
    static readonly Geometry tears=Shape("M0,-9 C-2,-4 -7,1 -7,4 C-7,12 7,12 7,4 C7,1 2,-4 0,-9 Z");
    static readonly Geometry chevron=Shape("M-9,-10 L9,0 L-9,10");
    static readonly Geometry sleep=Shape("M-7,-6 H7 L-7,6 H7");
    static readonly Geometry pout=Shape("M-13,13 Q0,-1 13,13");
    static readonly Geometry wave=Shape("M-17,11 Q-12,1 -6,10 T6,10 T17,10");
    static readonly Geometry snoot=Shape("M-8,0 H8 Q0,12 -8,0 Z");
    static readonly Geometry tongue=Shape("M-9,6 H9 V13 C9,25 -9,25 -9,13 Z");

    static void Stamp(DrawingContext c,Geometry g,Brush paint,double x=0,double y=0,
                      double width=0,double scale=1,double angle=0) {
        c.PushTransform(new TranslateTransform(x,y));
        if(angle!=0)c.PushTransform(new RotateTransform(angle));
        if(scale!=1)c.PushTransform(new ScaleTransform(scale,scale));
        c.DrawGeometry(width==0?paint:null,width==0?null:Stroke(paint,width),g);
        if(scale!=1)c.Pop();
        if(angle!=0)c.Pop();
        c.Pop();
    }
    static void Line(DrawingContext c,Brush b,double x,double y,double u,double v,double w=5) {
        c.DrawLine(Stroke(b,w),new Point(x,y),new Point(u,v));
    }
    static void Dot(DrawingContext c,Brush b,double x,double y,double rx,double ry) {
        c.DrawEllipse(b,null,new Point(x,y),rx,ry);
    }
    static void DrawRelief(DrawingContext c,double breath) {
        Stamp(c,closed,lamp,-38,-6+3*breath,6);
        Stamp(c,closed,lamp,38,-6+3*breath,6);
        Stamp(c,happy,lamp,0,0,5,1.17-.22*breath);
        Stamp(c,blush,rose,-48,10,4);
        Stamp(c,blush,rose,48,10,4);
    }
    static void DrawMood(DrawingContext c,Mood m,double a,bool compact=false) {
        // a rises and falls once, then the face rests until it blinks away.
        switch(m) {
        case Mood.Grin:
            Stamp(c,arc,lamp,-42,-3-2*a,6);Stamp(c,arc,lamp,42,-3-2*a,6);
            Stamp(c,happy,lamp,0,-2*a,5,1.15+.12*a);
            break;
        case Mood.Wink:
            Dot(c,lamp,-38,-2,6,11);
            Stamp(c,chevron,lamp,39,-1,6,1,180);
            Stamp(c,happy,lamp,0,0,5,1,-9);
            if(compact)Stamp(c,spark,gold,61,-11,0,.54);
            else Stamp(c,spark,gold,74,-7-3*a,0,.78+.36*a);
            break;
        case Mood.Love:
            Stamp(c,heart,rose,-42,-3,0,1+.3*a,-8);
            Stamp(c,heart,rose,42,-3,0,1+.3*a,8);
            Stamp(c,happy,lamp,0,0,5,1+.12*a);
            break;
        case Mood.Stars:
            Stamp(c,star,gold,-43,-3,0,1,-10+34*a);
            Stamp(c,star,gold,43,-3,0,1,10-34*a);
            Stamp(c,open,lamp,0,1,0,.85);
            break;
        case Mood.Peek:
            for(int s=-1;s<=1;s+=2) {
                double x=37*s+7*a;
                Dot(c,lamp,x,-3,15,16);
                Dot(c,ink,x-6+13*a,-2,7.5,9);
            }
            Line(c,lamp,-9+8*a,13,9+8*a,13);
            break;
        case Mood.Wow:
            for(int s=-1;s<=1;s+=2){
                c.DrawEllipse(null,Stroke(lamp,5),new Point(40*s,-3),11+2*a,14+2*a);
                if(compact)Line(c,gold,59*s,-10,66*s,-16-2*a,4);
                else{
                    Line(c,gold,67*s,-9,77*s,-16-3*a,4);
                    Line(c,gold,69*s,1,83*s,1,4);
                }
            }
            c.DrawEllipse(null,Stroke(lamp,5),new Point(0,9),6+2*a,8+2*a);
            break;
        case Mood.Doze:
            Stamp(c,closed,lamp,-37,-1+2*a,6); Stamp(c,closed,lamp,37,-1+2*a,6);
            Dot(c,lamp,0,10,5+3*a,4+4*a);
            Stamp(c,sleep,ice,68,-1-5*a,5,.68);
            Stamp(c,sleep,ice,88,-12-4*a,4);
            break;
        case Mood.Pout:
            for(int s=-1;s<=1;s+=2){
                Line(c,lamp,27*s,-4-a*3,52*s,-14-3*a,6);
                Dot(c,lamp,40*s,4,5,6);
                Stamp(c,blush,rose,64*s,10,4,1+.2*a);
            }
            Stamp(c,pout,lamp,0,1,5);
            break;
        case Mood.Cat:
            Stamp(c,whiskers,lamp,0,0,4);
            Stamp(c,arc,lamp,-37,-5-3*a,6,.88); Stamp(c,arc,lamp,37,-5-3*a,6,.88);
            Stamp(c,paw,lamp,0,1,4.5);
            Stamp(c,snoot,rose,0,-3);
            break;
        case Mood.Dizzy:
            Stamp(c,curl,lamp,-43,-3,4.6,1,175*a);
            Stamp(c,curl,lamp,43,-3,4.6,1,-175*a);
            Stamp(c,wave,lamp,0,1,5);
            break;
        case Mood.Shades:
            Stamp(c,glasses,lamp,0,-3-4*a);
            Line(c,lamp,-14,-11-4*a,14,-11-4*a);
            for(int s=-1;s<=1;s+=2) {
                double x=s*36+10*a;
                Line(c,ink,x-12,1-4*a,x-3,-9-4*a,4);
                Line(c,ink,x,1-4*a,x+9,-9-4*a,4);
            }
            Stamp(c,happy,lamp,0,8,5,.8,-10);
            break;
        case Mood.Tease:
            Dot(c,lamp,-38,-4,6,10);Dot(c,lamp,38,-4,6,10);
            Stamp(c,tongue,rose,0,0,0,.82+.22*a);
            Line(c,lamp,-15,5,15,5,5);
            break;
        case Mood.Sing:
            Stamp(c,arc,lamp,-36,-5,5.5);Stamp(c,arc,lamp,36,-5,5.5);
            Dot(c,lamp,0,8,9,7+5*a);
            Stamp(c,note,ice,80,1-5*a,4.5,1,8);
            Dot(c,ice,71,9-5*a,7,5);Dot(c,ice,89,8-5*a,7,5);
            break;
        case Mood.Shy:
            for(int s=-1;s<=1;s+=2) {
                Dot(c,lamp,32*s,2+3*a,5,6);
                Stamp(c,blush,rose,54*s,10,4,1.3);
                Line(c,lamp,39*s,-10-3*a,27*s,-15-3*a,4);
            }
            Stamp(c,happy,lamp,0,7,6,.61);
            break;
        case Mood.Laugh:
            Stamp(c,chevron,lamp,-43,-4-3*a,6);Stamp(c,chevron,lamp,43,-4-3*a,6,1,180);
            Stamp(c,open,lamp,0,-2,0,1.12+.23*a);
            break;
        case Mood.Cry:
            Stamp(c,closed,lamp,-40,-9,6,1,-15);Stamp(c,closed,lamp,40,-9,6,1,15);
            Stamp(c,tears,ice,-43,6+9*a);Stamp(c,tears,ice,43,12-7*a);
            Stamp(c,pout,lamp,0,4,5,.9);
            break;
        }
    }
}
}
