using System;
using System.Collections.Generic;
using System.Text;

namespace Aetheria.Nivel2
{
    public struct Jugada
    {
        public int From, To, Promotion;
        public Jugada(int from, int to, int promotion = 0) { From = from; To = to; Promotion = promotion; }
        public override string ToString() { return Casilla(From) + "-" + Casilla(To) + (Promotion != 0 ? "=" + " PCATDR"[Promotion] : ""); }
        public static string Casilla(int i) { return "" + (char)('a' + i % 8) + (i / 8 + 1); }
    }

    public sealed class Posicion
    {
        public int[] B = new int[64];
        public int Turn = 1, Rights = 15, Ep = -1, Halfmove = 0, Fullmove = 1;
        static readonly int[,] Knight = {{1,2},{2,1},{2,-1},{1,-2},{-1,-2},{-2,-1},{-2,1},{-1,2}};
        static readonly int[,] Dir = {{1,0},{-1,0},{0,1},{0,-1},{1,1},{-1,1},{1,-1},{-1,-1}};
        public static Posicion Inicial()
        {
            var p = new Posicion(); int[] row = {4,2,3,5,6,3,2,4};
            for(int i=0;i<8;i++) { p.B[i]=row[i]; p.B[i+8]=1; p.B[i+48]=-1; p.B[i+56]=-row[i]; }
            return p;
        }
        public Posicion Copy() { var p=(Posicion)MemberwiseClone(); p.B=(int[])B.Clone(); return p; }
        static bool Inside(int x,int y) { return x>=0 && x<8 && y>=0 && y<8; }
        public int King(int side) { return Array.IndexOf(B,side*6); }
        public bool Check(int side) { int k=King(side); return k<0 || Attacked(k,-side); }
        public bool Attacked(int at,int side)
        {
            int x=at%8,y=at/8;
            for(int d=-1;d<=1;d+=2) if(Inside(x+d,y-side) && B[x+d+8*(y-side)]==side) return true;
            for(int i=0;i<8;i++) { int a=x+Knight[i,0],b=y+Knight[i,1]; if(Inside(a,b)&&B[a+b*8]==side*2) return true; }
            for(int i=0;i<8;i++)
            {
                int a=x+Dir[i,0],b=y+Dir[i,1],dist=1;
                while(Inside(a,b))
                {
                    int p=B[a+b*8];
                    if(p!=0) { if(p==side*5 || (i<4&&p==side*4) || (i>=4&&p==side*3) || (dist==1&&p==side*6)) return true; break; }
                    a+=Dir[i,0]; b+=Dir[i,1]; dist++;
                }
            }
            return false;
        }
        void AddPawn(List<Jugada> moves,int f,int t)
        {
            if(t/8==0||t/8==7) for(int n=2;n<=5;n++) moves.Add(new Jugada(f,t,n));
            else moves.Add(new Jugada(f,t));
        }
        bool Target(int t,int side) { return B[t]*side<=0 && Math.Abs(B[t])!=6; }
        List<Jugada> Pseudo()
        {
            var moves=new List<Jugada>(48); int side=Turn;
            for(int f=0;f<64;f++)
            {
                int p=B[f]*side;if(p<=0)continue;int x=f%8,y=f/8;
                if(p==1)
                {
                    int ny=y+side;
                    if(Inside(x,ny)&&B[x+ny*8]==0)
                    { AddPawn(moves,f,x+ny*8); if(y==(side==1?1:6)&&B[x+(ny+side)*8]==0) moves.Add(new Jugada(f,x+(ny+side)*8)); }
                    for(int d=-1;d<=1;d+=2) if(Inside(x+d,ny))
                    { int t=x+d+ny*8; if((B[t]*side<0&&Math.Abs(B[t])!=6)||(t==Ep&&B[t]==0&&B[t-side*8]==-side)) AddPawn(moves,f,t); }
                }
                else if(p==2) for(int i=0;i<8;i++)
                { int a=x+Knight[i,0],b=y+Knight[i,1];if(Inside(a,b)&&Target(a+b*8,side))moves.Add(new Jugada(f,a+b*8)); }
                else
                {
                    int start=p==3?4:0,end=p==4?4:8;
                    for(int i=start;i<end;i++)
                    {
                        int a=x+Dir[i,0],b=y+Dir[i,1];
                        while(Inside(a,b))
                        { int t=a+b*8;if(Target(t,side))moves.Add(new Jugada(f,t));if(B[t]!=0||p==6)break;a+=Dir[i,0];b+=Dir[i,1]; }
                    }
                    if(p==6)
                    {
                        int home=side==1?0:56,mask=side==1?1:4;
                        if(f==home+4&&!Check(side))
                        {
                            if((Rights&mask)!=0&&B[home+7]==4*side&&B[home+5]==0&&B[home+6]==0&&SafeTransit(f,home+5,side))moves.Add(new Jugada(f,home+6));
                            if((Rights&(mask*2))!=0&&B[home]==4*side&&B[home+1]==0&&B[home+2]==0&&B[home+3]==0&&SafeTransit(f,home+3,side))moves.Add(new Jugada(f,home+2));
                        }
                    }
                }
            }
            return moves;
        }
        bool SafeTransit(int f,int t,int side)
        { var p=Copy();p.B[t]=p.B[f];p.B[f]=0;return !p.Attacked(t,-side); }
        public List<Jugada> Legal()
        {
            var legal=new List<Jugada>();int side=Turn;
            foreach(var m in Pseudo()) if(!After(m).Check(side))legal.Add(m);
            return legal;
        }
        public Posicion After(Jugada m) { var p=Copy();p.Play(m);return p; }
        public void Play(Jugada m)
        {
            int p=B[m.From],kind=Math.Abs(p),side=Turn, captured=B[m.To];
            if(kind==1 && m.To==Ep && captured==0 && m.From%8!=m.To%8) { captured=B[m.To-side*8];B[m.To-side*8]=0; }
            B[m.From]=0; B[m.To]=m.Promotion!=0?side*m.Promotion:p;
            if(kind==6)
            {
                Rights &= side==1?12:3;
                if(Math.Abs(m.To-m.From)==2)
                { int home=m.From/8*8,rook=m.To>m.From?home+7:home;B[m.To>m.From?home+5:home+3]=B[rook];B[rook]=0; }
            }
            foreach(int sq in new[]{0,7,56,63}) if(m.From==sq||m.To==sq) Rights &= ~(sq==0?2:sq==7?1:sq==56?8:4);
            Ep=kind==1&&Math.Abs(m.To-m.From)==16?(m.From+m.To)/2:-1;
            Halfmove=kind==1||captured!=0?0:Halfmove+1;
            if(side==-1)Fullmove++;
            Turn=-side;
        }
        public bool Capture(Jugada m) { return B[m.To]!=0 || (Math.Abs(B[m.From])==1 && m.To==Ep && m.From%8!=m.To%8); }
        public bool Insufficient()
        {
            int minors=0,bishopColor=-1;bool onlyBishops=true, same=true;
            for(int i=0;i<64;i++)
            { int k=Math.Abs(B[i]);if(k==0||k==6)continue;if(k!=2&&k!=3)return false;minors++;
              if(k==2)onlyBishops=false;
              else {int c=(i%8+i/8)%2;if(bishopColor>=0&&bishopColor!=c)same=false;bishopColor=c;} }
            return minors<=1||(onlyBishops&&same);
        }
        public string Key()
        {
            var s=new StringBuilder(72);foreach(int p in B)s.Append((char)('a'+p+6));
            int ep=-1;if(Ep>=0)foreach(var m in Legal())if(m.To==Ep&&Math.Abs(B[m.From])==1&&m.From%8!=m.To%8){ep=Ep;break;}
            return s.Append('|').Append(Turn).Append('|').Append(Rights).Append('|').Append(ep).ToString();
        }
        public static long Perft(Posicion p,int depth)
        { if(depth==0)return 1;long count=0;foreach(var m in p.Legal())count+=Perft(p.After(m),depth-1);return count; }
    }

    public static class IANivel2
    {
        static readonly int[] Values={0,100,320,330,500,900,0};
        static int Eval(Posicion p)
        {
            int score=0, material=0;
            for(int i=0;i<64;i++)material+=Values[Math.Abs(p.B[i])];
            for(int i=0;i<64;i++)
            {
                int v=p.B[i],k=Math.Abs(v);if(v==0)continue;int side=Math.Sign(v),x=i%8,y=i/8;
                int center=14-Math.Abs(2*x-7)-Math.Abs(2*y-7),advance=side==1?y:7-y;
                int value=Values[k];
                if(k==1)value+=advance*7+center*2;
                if(k==2||k==3)value+=center*5;
                if(k==4)value+=advance*2;
                if(k==6)
                {
                    if(material>2400) { value-=advance*14; if(x==6||x==2)value+=28;
                        for(int dx=-1;dx<=1;dx++) {int a=x+dx,b=y+side;if(a>=0&&a<8&&b>=0&&b<8&&p.B[a+8*b]==side)value+=13;}
                    } else value+=center*4;
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                    {int a=x+dx,b=y+dy;if(a>=0&&a<8&&b>=0&&b<8&&p.Attacked(a+b*8,-side))value-=11;}
                }
                else if(p.Attacked(i,-side))value-=p.Attacked(i,side)?value/14:value/5;
                score+=side*value;
            }
            return score;
        }
        static int Search(Posicion p,int depth,int alpha,int beta,int ply)
        {
            var moves=p.Legal();
            if(moves.Count==0)return p.Check(p.Turn)?-100000+ply:0;
            if(p.Halfmove>=100||p.Insufficient())return 0;
            if(depth==0)return Eval(p)*p.Turn;
            moves.Sort((a,b)=>Order(p,b).CompareTo(Order(p,a)));
            int best=-200000;
            foreach(var m in moves){int v=-Search(p.After(m),depth-1,-beta,-alpha,ply+1);best=Math.Max(best,v);alpha=Math.Max(alpha,v);if(alpha>=beta)break;}
            return best;
        }
        static int Order(Posicion p,Jugada m) {return (p.Capture(m)?1000+Values[Math.Abs(p.B[m.To])]-Values[Math.Abs(p.B[m.From])]/10:0)+Values[m.Promotion];}
        public static Jugada Choose(Posicion p,int depth=2)
        {
            var moves=p.Legal(); if(moves.Count==0)throw new InvalidOperationException("Sin jugadas legales");
            moves.Sort((a,b)=>Order(p,b).CompareTo(Order(p,a)));
            int best=-200000;Jugada result=moves[0];
            foreach(var m in moves){int val=-Search(p.After(m),Math.Max(0,depth-1),-200000,-best,1);if(val>best){best=val;result=m;}}
            return result;
        }
    }
}
