using Godot;
using System;
using static NationenUndKrieg.MeshKit;
namespace NationenUndKrieg;

public partial class VehiclePlan
{
    // Dimensions in metres, simplified for recognition at tactical zoom.
    // length, width, deck height, road wheels (negative = wheeled), turret centre, radius, barrel
    bool Fleet41()
    {
        if (!id.StartsWith("fr_") && !id.StartsWith("uk_") && !id.StartsWith("it_")) return false;
        if(id=="it_l3"){Cvl35();return true;}
        bool fr=id.StartsWith("fr_"), uk=id.StartsWith("uk_");
        string t=id[3..];
        // Profile stations: percent of half length, bottom and top in cm, percent of half width.
        (double length,double width,double h,double x,double r,double barrel,double[] stations,double[] centres,double rr)=id switch {
            "fr_ft" => (4.1,1.74,1.47,0.24,0.52,0.29,new double[]{-93,64,83,47,-69,43,105,53,-20,37,127,57,-8,37,147,57,37,37,147,57,56,40,119,55,73,60,79,52},new double[]{-70,-54,-38,-20,-4,12,31,47,63},0.14),
            "fr_r35" => (3.99,1.88,1.32,0.24,0.62,0.28,new double[]{-97,63,94,59,-79,37,110,72,-36,36,114,77,-24,36,132,80,33,36,132,81,50,36,125,76,63,38,94,71,91,55,84,60,98,66,75,54},new double[]{-65,-35,-5,28,59},0.26),
            "fr_r40" => (3.99,1.88,1.34,0.24,0.62,0.85,new double[]{-97,63,96,59,-79,38,113,72,-36,36,116,77,-24,36,134,80,33,36,134,81,50,36,125,76,63,38,94,71,91,55,84,60,98,66,75,54},new double[]{-72,-60,-46,-34,-20,-8,6,18,32,44,58,70},0.11),
            "fr_h35" => (4.22,1.95,1.33,0.22,0.62,0.28,new double[]{-97,57,86,63,-79,38,99,76,-32,37,110,76,-19,37,133,80,35,37,133,80,52,40,122,75,65,41,102,69,98,68,80,63},new double[]{-65,-42,-12,11,40,63},0.22),
            "fr_s35" => (5.3,2.12,1.61,0.36,0.78,1.16,new double[]{-98,70,102,65,-84,41,125,79,-41,41,128,84,-28,41,156,90,-19,41,161,91,31,41,161,91,47,41,149,89,59,41,111,82,89,59,97,75,99,79,88,69},new double[]{-78,-59,-43,-26,-10,9,25,42,58},0.19),
            "fr_amd" => (4.79,2.01,1.56,0.06,0.74,1.02,new double[]{-99,77,113,61,-79,65,122,65,-47,53,130,69,-29,46,156,86,24,46,156,86,41,46,142,77,52,56,106,62,92,70,99,60,99,87,95,55},new double[]{-64,64},0.47),
            "fr_ue" => (2.8,1.74,0.81,0,0,0,new double[]{-96,43,68,62,-59,29,75,66,-25,28,81,69,37,28,81,69,66,32,66,65,94,46,55,63},new double[]{-65,-43,-12,10,39,61},0.14),
            "fr_w15" => (4.5,1.85,0.91,0,0,0,new double[]{-100,60,111,91,-19,53,111,91,-14,53,76,84,28,54,76,84,32,54,116,49,96,67,110,45},new double[]{-74,-26,65},0.43),
            "fr_truck" => (7.08,2.25,1.18,0,0,0,new double[]{-100,83,118,94,26,83,118,94,28,65,137,80,58,65,137,80,62,72,165,56,99,81,154,53},new double[]{-42,71},0.5),
            "fr_moto" => (2.24,1.61,0.8,0,0,0,new double[]{},new double[]{-66,66},0.34),
            "uk_light" => (4.01,2.08,1.41,-0.46,0.69,0.53,new double[]{-97,52,109,64,-82,32,123,79,-60,32,141,84,19,32,141,84,39,32,136,78,46,32,102,74,89,49,79,65,96,62,74,63},new double[]{-66,-31,20,55},0.31),
            "uk_a9" => (5.79,2.5,1.72,-0.08,0.91,1.28,new double[]{-98,62,96,62,-74,42,128,73,-38,42,128,78,-31,42,172,81,25,42,172,81,32,42,132,77,71,42,132,72,76,52,97,70,96,71,85,64},new double[]{-68,-41,-19,19,41,68},0.29),
            "uk_matilda" => (5.61,2.51,1.62,0.23,0.85,1.27,new double[]{-99,73,119,80,-74,44,133,88,-34,43,136,87,-25,43,162,88,35,43,162,88,59,43,136,74,84,54,111,64,100,86,97,51},new double[]{-72,-58,-40,-26,-8,6,24,38,56,70},0.18),
            "uk_val" => (5.41,2.63,1.42,0.28,0.81,1.25,new double[]{-98,63,99,67,-76,42,119,79,-32,42,118,80,-23,42,142,82,37,42,142,82,59,42,118,72,95,65,86,63},new double[]{-68,-41,-19,19,41,68},0.27),
            "uk_churchill" => (7.44,3.25,1.66,0.48,1.04,1.24,new double[]{-99,88,138,60,-84,52,154,62,-48,48,154,63,-39,48,166,64,39,48,166,64,60,48,151,60,69,49,118,59,77,78,99,57},new double[]{-76,-61,-46,-31,-16,-1,14,29,44,59,74},0.24),
            "uk_crusader" => (5.97,2.77,1.43,0.15,1.09,1.27,new double[]{-97,64,99,74,-81,42,116,77,-39,42,117,82,-31,42,143,93,31,42,143,93,47,42,118,82,68,44,107,71,99,73,80,66},new double[]{-67,-34,-1,32,65},0.44),
            "uk_dingo" => (3.17,1.71,1.16,0,0,0.45,new double[]{-98,76,96,55,-81,55,112,61,-38,41,117,74,-29,38,117,95,28,38,116,95,63,54,94,59,99,75,83,52},new double[]{-62,62},0.41),
            "uk_carrier" => (3.65,2.06,1.09,0,0,0.52,new double[]{-98,42,92,86,-77,34,93,89,14,34,93,89,20,34,108,94,81,34,109,94,98,65,98,89},new double[]{-55,0,39},0.3),
            "uk_quad" => (4.5,2.29,1.14,0,0,0,new double[]{-98,83,125,81,-71,61,158,89,-34,59,209,90,19,59,209,90,41,59,139,87,92,67,129,56,98,84,119,54},new double[]{-57,57},0.48),
            "uk_truck" => (6.18,2.24,1.17,0,0,0,new double[]{-100,85,117,96,32,85,117,96,34,69,147,86,74,69,147,86,77,75,147,65,99,77,144,64},new double[]{-50,76},0.49),
            "uk_moto" => (2.083,0.787,0.8,0,0,0,new double[]{},new double[]{-67,67},0.33),
            "it_m13" => (4.94,2.21,1.59,0.32,0.76,1.12,new double[]{-98,59,91,65,-80,39,114,72,-42,39,114,76,-35,39,159,85,41,39,159,85,54,39,115,82,93,56,91,70,99,73,80,67},new double[]{-69,-51,-31,-13,11,29,49,67},0.2),
            "it_m14" => (4.94,2.21,1.59,0.32,0.76,1.12,new double[]{-98,59,91,65,-80,39,115,72,-42,39,115,76,-35,39,159,85,41,39,159,85,54,39,115,82,93,56,91,70,99,73,80,67},new double[]{-69,-51,-31,-13,11,29,49,67},0.2),
            "it_ab41" => (5.2,1.92,1.61,0.19,0.65,0.86,new double[]{-99,88,101,62,-87,63,122,66,-53,53,123,69,-32,47,161,92,31,47,161,92,46,51,127,69,89,66,103,60,99,87,94,56},new double[]{-62,62},0.49),
            "it_tl37" => (4.25,1.83,1.01,0,0,0,new double[]{-97,62,116,84,-53,52,114,82,-38,52,77,82,28,52,77,82,34,52,126,51,91,68,119,48},new double[]{-50,50},0.52),
            "it_spa" => (3.6,1.49,0.86,0,0,0,new double[]{-100,52,91,85,-71,35,98,86,-44,35,77,86,19,35,77,86,33,35,101,66,91,52,87,54},new double[]{-65,66},0.34),
            "it_truck" => (6.21,2.18,1.16,0,0,0,new double[]{-100,85,116,94,40,85,116,94,41,67,142,89,94,68,142,89,100,88,137,78},new double[]{-39,68},0.46),
            "it_moto" => (2.22,0.82,0.83,0,0,0,new double[]{},new double[]{-66,66},0.34),
            _ => throw new ArgumentException(id)
        };
        int count=t is "amd" or "ab41" or "dingo" or "tl37" or "spa" or "w15" or "quad" or "truck" or "moto" ? -centres.Length : centres.Length;
        Color C(string hex)=>Color.FromHtml(hex).SrgbToLinear();
        Color paint=fr?C(t switch{"s35"=>"798451","h35"=>"686939","ft"=>"7b7448",_=>"697451"}):
          uk?C(t switch{"churchill"=>"56583e","val"=>"998866","matilda"=>"c4aa70","light"=>"636b45",_=>"aa9566"}):
          C(t switch{"m14"=>"ba8e52","ab41"=>"c09761",_=>"bfa06c"});
        Color trim=paint*.66f; trim.A=1;
        Color glass=C("303d40");
        var body=new MeshKit(); var turret=new MeshKit(); var gun=new MeshKit();
        var mat=Ground.Mat(1.15f,.48f);
        mat.Shader=GD.Load<Shader>("res://shaders/fleet41.gdshader");
        mat.SetShaderParameter("scheme",fr?1:uk?(t is "matilda" or "crusader" or "dingo" or "quad" ? 2:4):t=="m13"?0:3);
        mat.SetShaderParameter("enamel",new Vector3(paint.R,paint.G,paint.B));
        mat.SetShaderParameter("seed41",(float)(length*3.71)); var metal=Ground.Mat(5,.48f);
        // Width is measured across external fittings. Leave space for track pins, side plates and intakes.
        double margin=t switch{
            "churchill"=>.132,"s35"=>.106,"val" or "a9"=>.082,"matilda" or "m13" or "m14"=>.068,
            "r35" or "r40" or "h35" or "ft" or "light" or "crusader"=>.056,
            "amd" or "ab41"=>.060,_=>0
        };
        double a=length/2,b=width/2-margin,tw=width*.16,tc=b-tw/2;
        Half=(float)a; Wide=(float)(width/2); Rear=-Half; HalfTrack=(float)tc;
        Tracked=count>0; HasTurret=r>0;
        Vector2 V(double u,double v)=>new((float)u,(float)v);
        void Wheel(double px,double py,double z,double radius,double depth,int side,bool steer=false,bool spare=false){
            var k=new MeshKit();
            void Disk(double rad,double start,double end,Color col)=>k.Rod(P(0,start,0),P(0,end,0),rad,col,24);
            if(t=="moto"){
                k.Lathe(Vector3.Zero,Vector3.Back,new (double,double)[]{(radius-.063,-.025),(radius-.033,-.05),(radius,-.026),(radius,.026),(radius-.033,.05),(radius-.063,.025),(radius-.063,-.025)},28,Rubber);
                Disk(.081,-.057,.057,Steel);
                for(int j=0;j<22;j++)k.Rod(P(0,j%2==0?.043:-.043,0),P((radius-.042)*Math.Cos(j*Math.Tau/22),0,(radius-.042)*Math.Sin(j*Math.Tau/22)),.005,Steel,4);
            } else {
            bool endWheel=Tracked && Math.Abs(px)>a*.77 && z>radius+.095;
            var axis=P(0,side,0);
            double lip=depth*.5;
            Disk(radius,-lip,lip,endWheel?trim:Rubber);
            Disk(radius*(Tracked?.904:.654),-depth*.51,depth*.51,trim);
            double d=radius*(Tracked?.90:.644);
            k.Lathe(Vector3.Zero,axis,new (double,double)[]{
                (0,lip-.008),(d,lip-.008),(d,lip+.018),(d*.934,lip+.024),
                (d*.861,lip+.023),(d*.82,lip+.007),(d*.58,lip+.007),
                (d*.42,lip+.032),(d*.304,lip+.036),(d*.285,lip+.064),(d*.223,lip+.079),(0,lip+.079)},20,paint);
            for(int j=0;j<8;j++){
                double q=j*Math.PI/4;
                Vector3 Point(double distance,double delta)=>P(d*distance*Math.Cos(q),side*(lip+delta),d*distance*Math.Sin(q));
                k.Rod(Point(.396,.031),Point(.396,.045),d*.055,Steel,6);
                if(endWheel || t=="ft" || t=="crusader")k.Rod(Point(.692,.007),Point(.692,.012),d*(endWheel?.125:.072),Dark,9);
            }
            if(endWheel)for(int j=0;j<16;j++){
                int n=k.Count;
                k.Box(-.025,.025,-lip*.85,lip*.85,radius-.014,radius+.022,Steel,.003);
                k.Transform(n,new Transform3D(new Basis(Vector3.Back,(float)(j*Math.PI/8)),Vector3.Zero));
            }
            }
            if(!Tracked) for(int j=0;j<28;j++){
                int n=k.Count;
                k.Box(-.027,.027,-depth*.46,depth*.46,radius-.012,radius+.013,Rubber,.003);
                k.Transform(n,new Transform3D(new Basis(Vector3.Back,(float)(j*Math.Tau/28)),Vector3.Zero));
            }
            Parts.Add(new Part{Parent=spare?1:4,Mesh=k.Build(metal),Pos=P(px,py,z),R=(float)radius,Side=side,Steer=steer});
        }
        bool solo=t=="moto"&&!fr;
        int[] signs={-1,1};
        void Rivets(MeshKit k,Vector3 u,Vector3 v,int number,double size=.016){
            for(int i=0;i<=number;i++)k.Ball(u.Lerp(v,(float)i/number),Vector3.One*(float)size,6,trim);
        }
        Color shade=C("302e27"), webbing=C("776442"), oxide=C("513e2f");
        bool cruiser=t=="crusader",churchill=t=="churchill",val=t=="val",matilda=t=="matilda";
        bool british=uk && HasTurret;
        void Grab(MeshKit k,double xx,double y,double z,double half=.09){
            foreach(int s in signs)k.Rod(P(xx+s*half,y,z),P(xx+s*half,y,z+.048),.011,Steel,6);
            k.Rod(P(xx-half,y,z+.048),P(xx+half,y,z+.048),.012,Steel,6);
        }
        void Bin(MeshKit k,double xx,double y,double z,double l,double w,double height,Color c){
            k.Box(xx-l,xx+l,y-w,y+w,z,z+height,c,.016);
            k.Box(xx-l-.008,xx+l+.008,y-w-.008,y+w+.008,z+height-.047,z+height-.033,shade,.003);
            k.Box(xx-l-.013,xx+l+.013,y-w-.013,y+w+.013,z+height-.033,z+height,paint,.007);
            foreach(int s in signs){
                double q=xx+l*.65*s;
                k.Box(q-.022,q+.022,y-w-.022,y+w+.022,z+height-.086,z+height+.006,trim,.004);
                k.Rod(P(q,y-w-.025,z+height-.061),P(q,y+w+.025,z+height-.061),.011,Steel,6);
            }
        }
        void Drum(MeshKit k,double xx,double y,double z,double radius,double height){
            Vector3 p=P(xx,y,z);
            k.Lathe(p,Vector3.Up,new (double,double)[]{(0,0),(radius,0),(radius,.034),(radius*.928,.05),(radius*.912,height-.027),(radius*.84,height),(0,height)},24,trim);
            k.Rod(p+Vector3.Up*(float)height,p+Vector3.Up*(float)(height+.026),radius*.872,paint,24);
            for(int i=0;i<8;i++){
                double phi=i*Math.Tau/8;
                int n=k.Count;
                k.Box(radius*.887,radius*.956,-.063,.063,height*.42,height*.67,Dark,.003);
                k.Transform(n,new Transform3D(new Basis(Vector3.Up,(float)phi),p));
            }
            k.Box(xx-.013,xx+.013,y-radius*.841,y+radius*.841,z+height+.026,z+height+.03,shade,.001);
            Grab(k,xx,y+.079,z+height+.023,.076);
        }
        void Optic(MeshKit k,double xx,double y,double z){
            k.Rod(P(xx,y,z-.02),P(xx,y,z+.026),.098,trim,14);
            k.Box(xx-.05,xx+.061,y-.078,y+.078,z+.021,z+.098,paint);
            k.Box(xx+.059,xx+.064,y-.061,y+.061,z+.045,z+.08,Dark,.001);
            k.Box(xx-.047,xx+.076,y-.081,y+.081,z+.095,z+.108,trim,.003);
        }
        void Visor(double xx,double y,double z,double w){
            body.Box(xx-.136,xx+.032,y-w,y+w,z-.087,z+.118,trim);
            body.Box(xx+.028,xx+.051,y-w+.028,y+w-.028,z-.012,z+.046,Dark,.002);
            body.Box(xx+.02,xx+.091,y-w-.015,y+w+.015,z+.047,z+.084,paint);
            foreach(int s in signs)body.Rod(P(xx+.029,y+s*w*.87,z-.044),P(xx+.051,y+s*w*.87,z-.044),.015,Steel,6);
        }
        void TowEyes(double xx,double y,double z){
            body.Box(xx-.094,xx+.018,y-.064,y+.064,z-.107,z+.087,trim);
            for(int j=0;j<10;j++){
                Vector3 Pt(int i)=>P(xx+.068*Math.Sin(i*Math.PI/10),y,z-.018+.069*Math.Cos(i*Math.PI/10));
                body.Rod(Pt(j),Pt(j+1),.016,Steel,6);
            }
        }
        void Stow(double xx,double y,double z,double l){
            body.Rod(P(xx-l,y,z),P(xx+l,y,z),.112,webbing,16);
            foreach(double f in new[]{-.68,.68})body.Rod(P(xx+f*l-.022,y,z),P(xx+f*l+.022,y,z),.116,shade,14);
        }
        if(Tracked){
            bool church=t=="churchill",ft=t=="ft",cr=t=="crusader";
            double high=t switch{"ft"=>1.33,"churchill"=>1.66,"matilda"=>1.31,"s35"=>1.19,"carrier"=>.83,"ue"=>.72,"crusader"=>1.09,_=>Math.Min(1.06,h*.79)};
            double R(int j)=>t is "val" or "a9" && (j==0||j==count-1)?.388:rr;
            double frontR=ft?.54:church?.445:high*.304,backR=ft?.29:church?.46:high*.29;
            double fx=a-frontR-.05,bx=-a+backR+.05;
            // Tangential chain around the two end wheels and outboard road wheels.
            var circles=new (double X,double Z,double R)[]{
                (centres[0]*a/100,R(0)+.05,R(0)),
                (centres[^1]*a/100,R(count-1)+.05,R(count-1)),
                (fx,high-frontR,frontR),(bx,(ft?1.01:high)-backR,backR)};
            double Tangent(int j){
                var u=circles[j%4];var v=circles[(j+1)%4];
                double dx=v.X-u.X,dz=v.Z-u.Z;
                return Math.Atan2(dz,dx)-Math.Acos(Math.Clamp((u.R-v.R)/Math.Sqrt(dx*dx+dz*dz),-1,1));
            }
            for(int j=0;j<4;j++){
                var c=circles[j];double m=Tangent(j+3),n=Tangent(j);
                if(n<m)n+=Math.Tau;
                int N=(int)Math.Ceiling((n-m)*8);
                for(int u=0;u<=N;u++){
                    double angle=m+(n-m)*u/Math.Max(1,N);
                    Loop.Add(V(c.X+c.R*Math.Cos(angle),c.Z+c.R*Math.Sin(angle)));
                }
            }
            for(int j=0;j<Loop.Count;j++)LoopLen+=Loop[j].DistanceTo(Loop[(j+1)%Loop.Count]);
            Links=(int)(LoopLen/(church?.198:ft?.159:cr?.15:.119));
            double pitch=LoopLen/Links;
            var link=new MeshKit();
            link.Box(-pitch*.5,pitch*.5,-tw/2,tw/2,-.032,.032,Steel,.004);
            link.Box(-.019,.019,-tw*.49,tw*.49,-.049,-.031,trim,.002);
            link.Rod(P(.39*pitch,-tw*.54,0),P(.39*pitch,tw*.54,0),.018,Steel,6);
            link.Box(-.022,.022,-.022,.022,.03,.081,Steel,.003);
            Link=link.Build(metal);
            foreach(int s in signs){
                double y=s*tc,face=s*(b+.014);
                body.Box(bx,fx,y-tw*.16,y+tw*.16,high*.45,high*.82,trim);
                for(int j=0;j<count;j++){
                    double xx=centres[j]*a/100,rad=R(j);
                    Wheel(xx,y,rad+.049,rad,tw*.79,s);
                    if(!val && t!="a9" && !cr && !church && t!="s35" && t!="matilda" && t!="r40" && j%2==0 && j+1<count){
                        double end=centres[j+1]*a/100,mid=(xx+end)/2;
                        double z=high*.61;
                        foreach(var q in new[]{xx,end})body.Rod(P(q,face,rad+.05),P(mid,face,z),.042,trim);
                        body.Rod(P(mid,y,z),P(mid,face+s*.04,z),.067,paint);
                        if(t is "m13" or "m14" or "ft")for(int l=0;l<3;l++)
                            body.Box(xx+.032*l,end-.032*l,face-.034,face+.034,z+.023*l,z+.023*l+.018,Steel,.003);
                    }
                }
                foreach(int j in new[]{2,3}){
                    var q=circles[j];Wheel(q.X,y,q.Z,q.R-.033,tw*.82,s);
                    body.Rod(P(q.X,y,q.Z),P(q.X*.68,y*.79,q.Z*.86),.091,Steel);
                }
                int rolls=t switch{"crusader" or "churchill" or "carrier"=>0,"ft"=>6,"light"=>1,"s35"=>2,_=>3};
                for(int j=1;j<=rolls;j++){
                    double u=(double)j/(rolls+1);
                    Wheel(bx+(fx-bx)*u,y,high-.124-(ft?.32*(1-u):0),.099,tw*.59,s);
                }
                if(t!="ft"&&!church){
                    double start=t=="m13"?.33*a:bx;
                    body.Box(start,fx,y-tw*.576,y+tw*.576,high+.049,high+.087,paint);
                    foreach(double tip in new[]{fx,start}) {
                        if(tip==start&&start>0)continue;
                        double end=tip+Math.Sign(tip)*.23;
                        body.Extrude(new[]{V(tip,high+.048),V(end,high-.113),V(end,high-.07),V(tip,high+.09)},y-tw*.575,y+tw*.575,paint,.004);
                    }
                }
                if(val||t=="a9"){
                    foreach(int g in signs){ double p=g*.42*a;body.Rod(P(p,y,.66),P(p,face,.66),.107,trim);
                    for(int n=0;n<3;n++){int idx=g<0?2-n:3+n;body.Rod(P(a*centres[idx]/100,face,R(idx)+.05),P(p+g*.088,face,.625),.048,trim);}
                    for(int j=-6;j<=6;j++)body.Rod(P(p+j*.058,face,.615),P(p+j*.058+.043,face,.615),.068,Steel,8);}
                }
                if(t=="m13")body.Box(bx,-a*.45,y-tw*.58,y+tw*.58,high+.044,high+.088,paint);
                if(church){
                    body.Box(2.499,3.295,y-.223,y+.223,.674,1.59,trim);
                    body.Box(-3.246,-2.649,y-.22,y+.22,.63,1.56,trim);
                }
                if(t is "matilda" or "churchill" or "r40" or "s35" or "ft"){
                    double bottom=high*(church?.32:t=="ft"?.35:.29),top=ft?.72:high+(church?-.08:.045);
                    double len=church?a*.85:fx*.99;
                    body.Extrude(new[]{V(-len,bottom+.26),V(-len+.32,bottom),V(len-.19,bottom),V(len,bottom+.22),V(len,top),V(-len,top)},face-.029,face+.029,paint);
                    int panels=t=="r40"?6:church?3:ft?1:5;
                    double dx=1.8*len/panels;
                    for(int j=0;j<panels;j++){
                        double xx=(j-(panels-1)*.5)*dx;
                        if(t=="matilda" || church && j==1){
                            double w=dx*.345,z=bottom+.135;
                            body.Extrude(new[]{V(xx-w,z),V(xx+w,z),V(xx+w,top-.23),V(xx+w*.65,top-.11),V(xx-w*.65,top-.11),V(xx-w,top-.23)},face-.043,face+.043,trim);
                            body.Box(xx-w*.88,xx+w*.88,face-.053,face+.053,z+.025,top-.21,paint);
                        } else if(!ft){
                            body.Rod(P(xx-dx*.48,face,top-.01),P(xx-dx*.48,face,bottom+.054),.037,trim);
                        }
                    }
                    Rivets(body,P(-len+.09,face+s*.03,top-.061),P(len-.09,face+s*.03,top-.061),21);
                }
            }
        } else {
            double rad=rr;
            foreach(int s in signs){
                for(int j=0;j<centres.Length;j++){
                    if(t=="moto" && s==1 && (solo||j==1))continue;
                    double xx=t=="moto"&&s==1?-.19:centres[j]*a/100;
                    double y=t=="moto"?(s==1?.78:solo?0:-.30):s*tc;
                    Wheel(xx,y,rad+.013,rad,t=="moto"?.092:tw*.88,s,j==centres.Length-1);
                    if(t!="moto")body.Rod(P(xx,0,rad),P(xx,y,rad),.073,Steel);
                    double depth=t=="moto"?.067:tw*.59;
                    for(int k=-5;k<5;k++){
                        Vector2 Arc(int l,double d)=>V(xx+Math.Sin(l*.233)*(rad+d),rad+.014+Math.Cos(l*.233)*(rad+d));
                        body.Extrude(new[]{Arc(k,.049),Arc(k+1,.049),Arc(k+1,.082),Arc(k,.082)},y-depth,y+depth,paint,.002);
                    }
                }
                if(t=="ab41") Wheel(-.17,s*tc,.91,.47,.253,s,false,true);
                if(t=="w15")foreach(double q in new[]{.962,.167})Wheel(q*a,s*.533,.465,.17,.142,s,false,true);
            }
        }
        if(t=="moto"){
            double y=solo?0:-.30;
            void Bar(double u,double z,double v,double z2,double rad,Color col)=>body.Rod(P(u,y,z),P(v,y,z2),rad,col);
            Bar(-.71,.34,.44,.91,.037,paint); Bar(-.7,.34,.21,.28,.031,paint);
            Bar(.21,.28,.46,.91,.026,Steel); Bar(.72,.34,.39,1.05,.046,paint);
            body.Rod(P(.41,y-.34,1.041),P(.41,y+.34,1.041),.02,Steel);
            Bar(.47,.91,.65,.91,.109,paint);Bar(.65,.91,.66,.91,.087,White);
            body.Ball(P(.146,y,.784),P(.284,.168,.127),18,paint);
            body.Box(-.82,-.075,y-.143,y+.143,.756,.823,Rust);
            body.Ball(P(-.08,y,.41),P(.197,.142,.17),14,Steel);
            for(int k=0;k<6;k++){
                if(fr)body.Rod(P(.09,y-.255,.32+k*.038),P(.09,y+.255,.32+k*.038),.037,Steel);
                else if(uk)Bar(.09,.41+k*.046,.09,.445+k*.046,.118,Steel);
                else Bar(.04+k*.044,.44,.072+k*.044,.44,.112,Steel);
            }
            foreach(int sign in signs){
                double yy=y+sign*.188;
                body.Rod(P(-.98,yy,.253),P(.17,yy,.253),.042,Steel);
                body.Box(-.89,-.47,yy-.075,yy+.075,.434,.71,trim);
                body.Box(-.86,-.51,yy-.08,yy+.08,.61,.68,Rust);
            }
            if(fr){
                body.Rod(P(-.2,y,.31),P(-.2,.77,.31),.046,Steel);
                body.Box(-.86,.46,.027,.675,.27,.55,paint);
                body.Ball(P(.46,.35,.408),P(.36,.323,.143),16,paint);
                body.Rod(P(-.64,.348,.565),P(-.64,.348,.671),.308,Rubber,24);
                body.Rod(P(-.64,.348,.67),P(-.64,.348,.677),.212,paint,20);
            }
            Inst(1,body,mat);return true;
        }

        // Eight-sided hull sections at each station of the side elevation.
        bool cast=fr && t is "r35" or "r40" or "h35" or "s35";
        bool utility=t is "truck" or "tl37" or "spa" or "w15" or "quad";
        double bevel=cast?.23:t=="ab41"?.29:utility?.035:.107;
        Vector3[]? prev=null;
        for(int i=0;i<stations.Length;i+=4){
            double xx=stations[i]*a/100,lo=stations[i+1]/100,hi=stations[i+2]/100,w=stations[i+3]*b/100;
            double mid=lo+(hi-lo)*.46;
            Vector3[] row={P(xx,-w*.82,lo),P(xx,w*.82,lo),P(xx,w,mid),P(xx,w,hi-(hi-lo)*bevel),
                P(xx,w*(1-bevel),hi),P(xx,-w*(1-bevel),hi),P(xx,-w,hi-(hi-lo)*bevel),P(xx,-w,mid)};
            for(int k=0;k<8;k++){
                int j=(k+1)%8;
                if(prev!=null){
                    Vector3 hint=(row[k]+row[j]+prev[j]+prev[k])/4-P(xx,0,mid);
                    hint.X=0;
                    if(k==4)hint.Y=1;
                    body.Quad(prev[k],prev[j],row[j],row[k],hint,k==0?trim:paint);
                }
                if(i==0||i+4==stations.Length)body.Tri(P(xx,0,mid),row[k],row[j],Vector3.Right*(i==0?-1:1),paint);
            }
            prev=row;
        }
        if(utility){
            body.Box(-a-.012,a+.025,-.421,.421,.52,.856,Steel);
            bool truck=t=="truck",quad=t=="quad";
            Cab=truck||quad;
            double w=b*(truck?.835:quad?.852:.799),roof=truck?2.46:t=="spa"?1.53:quad?2.09:1.78;
            double nose=truck?(uk?.74:fr?.58:.963)*a:quad?.39*a:.29*a;
            double sill=truck?1.48:quad?1.38:t=="spa"?.936:1.08;
            if(!truck&&!quad)body.Box(nose-.097,nose+.112,-w,w,.706,sill+.038,paint);
            if(truck){
                double rear=a*(fr?.26:uk?.32:.40);
                body.Box(rear,nose,-w,w,1.24,roof-.56,paint);
                body.Box(rear,nose,-w+.026,w-.026,roof-.56,roof-.08,glass);
                body.Box(rear-.04,nose+.053,-w-.04,w+.04,roof-.08,roof+.02,paint,.035);
                for(double i=rear;i<nose;i+=.31)
                    body.Box(i,i+.02,-w-.01,w+.01,1.43,1.63,trim);
                for(int j=0;j<5;j++){
                    body.Box(-a,rear-.08,-b,b,h+.105*j,h+.104+.105*j,paint,.005);
                }
                body.Box(-a+.025,rear-.108,-b*.984,b*.984,h+.521,roof+.23,C(fr?"776651":uk?"66694e":"9a845d"),.102);
                for(double xx=-a+.14;xx<rear-.085;xx+=.71)
                    body.Box(xx,xx+.036,-b*.996,b*.996,h,roof+.246,trim);
                foreach(int sign in signs){
                    double yy=sign*w;
                    body.Rod(P(nose,yy,1.94),P(nose,yy+sign*.294,2.24),.014,Steel);
                    body.Box(nose-.021,nose+.008,yy+sign*.294-.065,yy+sign*.294+.065,2.18,2.34,trim);
                    foreach(double u in new[]{rear,nose})body.Rod(P(u,yy,1.58),P(u,yy,roof),.047,paint);
                }
                body.Rod(P(nose,0,1.64),P(nose,0,roof),.033,paint);
            }else{
                int n=body.Count;
                body.Box(-.018,.018,-w,w,0,roof-sill,glass);
                for(int j=-1;j<=1;j++)body.Rod(P(0,j*w,0),P(0,j*w,roof-sill),.029,paint);
                body.Rod(P(0,-w,roof-sill),P(0,w,roof-sill),.032,paint);
                body.Transform(n,new Transform3D(new Basis(Vector3.Back,quad?.53f:.17f),P(nose,0,sill)));
                foreach(int sign in signs){
                    double yy=(quad?b*.907:w)*sign;
                    if(quad){
                        body.Box(-.72,.489,yy-.026,yy+.026,1.47,1.924,glass);
                        body.Box(-.18,-.141,yy-.034,yy+.034,1.46,1.94,paint);
                        body.Box(-.42,.53,yy-.031,yy+.031,1.05,1.41,trim);
                    }else{
                        foreach(double z in new[]{.018,-.46}){
                            body.Box(a*z-.167,a*z+.167,yy*.49-.142,yy*.49+.142,.607,.822,trim);
                            body.Box(a*z-.27,a*z+.27,yy*.49-.26,yy*.49+.26,.804,.89,Rust);
                            body.Box(a*z-.28,a*z-.204,yy*.49-.26,yy*.49+.26,.89,1.18,trim);
                            Seats.Add((P(a*z,yy*.49,.89),0));
                        }
                        if(t=="tl37")body.Rod(P(-.76,yy,1.01),P(-.76,yy,2.05),.021,trim);
                    }
                }
            }
            double grille=truck?(fr?1.48:1.35):t=="spa"?.84:1.08;
            body.Box(a-.124,a+.022,-.393,.393,grille-.401,grille,trim);
            for(int j=-6;j<=6;j++)body.Box(a+.019,a+.038,j*.056-.014,j*.056+.014,grille-.38,grille-.021,Dark,.003);
            body.Box(a-.05,a+.09,-b*.91,b*.91,.571,.68,Steel);
            if(t=="spa"||quad)body.Rod(P(-a,0,1.012),P(-a-.17,0,1.012),rr,Rubber,24);
        }else{
            if(t=="ft"){
                foreach(int s in signs)body.Rod(P(-a*.84,s*.32,.62),P(-a-.85,s*.32,.368),.052,Steel);
                body.Box(-a-.9,-a-.38,-.38,.38,.36,.415,trim);
            }
            if(t=="s35"){
                body.Box(-.387,.211,-.984,-.937,.962,1.446,trim);
                body.Box(-.362,.186,-.993,-.952,.989,1.418,paint);
                body.Rod(P(-.31,-1,1.061),P(-.31,-1,1.337),.026,Steel);
            }
            if(t=="amd")body.Box(a*.962,a+.001,-.463,.463,.883,.929,trim);
            if(t=="ab41")body.Rod(P(-a*.91,0,1.056),P(-a-.018,0,.99),.033,Steel);
            if(t is "ue" or "carrier" or "dingo"){
                foreach(int s in signs){
                    double yy=s*b*.82;
                    if(t=="ue")body.Ball(P(.34,s*.35,h-.04),P(.318,.308,.342),20,paint);
                    {
                        body.Box(-a*.955,-a*.265,yy-.045,yy+.045,h-.17,h+.192,paint);
                        Seats.Add((P(.31,s*.35,h),0)); Seats.Add((P(-.51,s*.35,h-.08),0));
                    }
                    if(t is "carrier" or "dingo"){
                        body.Box(-.43,a*.578,yy-.063,yy+.063,h-.044,h+.357,paint);
                        body.Box(-.47,-.395,-b*.86,b*.86,h-.033,h+.301,trim);
                    }
                }
                Cab=t=="ue";
                body.Box(-a*.955,-a*.89,-b*.836,b*.836,h-.15,h+.196,paint);
                if(t=="carrier")body.Box(-1.54,.176,-.293,.293,.9,1.34,trim);
                if(t is "carrier" or "dingo")body.Box(a*.54,a*.62,-b*.85,b*.85,h-.067,h+.344,paint);
            }else{
                double rear=t switch{"s35"=>1.265,"ft"=>.946,"churchill"=>1.551,"amd"=>1.239,"ab41"=>1.231,_=>h*.74};
                for(int j=0;j<13;j++){
                    double xx=-a*(.77-j*.021);
                    if(t=="m14")body.Box(-1.92,-1.177,(j-6)*.094-.02,(j-6)*.094+.02,1.141,1.183,trim);
                    else body.Box(xx,xx+.026,-b*.455,b*.455,rear-.051,rear+.044,trim,.003);
                }
                double fx=t switch{"churchill"=>.54,"m13" or "m14" or "s35"=>.391,"ft"=>.37,"amd" or "ab41"=>.342,"a9"=>.4,_=>.36};
                double fz=t=="a9"?1.56:h-.061;

                if(!british&&!cast && t!="m13" && t!="m14"){body.Box(a*fx-.22,a*fx+.166,-.421,-.064,fz-.09,fz+.14,paint);
                body.Box(a*fx+.162,a*fx+.181,-.374,-.101,fz+.024,fz+.084,Dark,.003);}
                foreach(int s in signs){
                    double y=s*b*.684;
                    body.Rod(P(-a*.62,y,rear+.023),P(-a*.62,0,rear-.141),.062,Steel);
                    body.Rod(P(-a*.911,y,rear-.05),P(-a*.524,y,rear+.042),.081,Rust);
                    body.Rod(P(-a*.885,y,rear-.05),P(-a*.97,y,rear+.081),.039,Steel);
                    if(t is "m13" or "m14"){
                        Rivets(body,P(-.305*a,s*b*.85,h-.165),P(.398*a,s*b*.85,h-.165),14);
                        Rivets(body,P(.385*a,s*b*.85,h-.18),P(.385*a,s*b*.85,h-.49),5);
                        body.Box(-.565,-.022,y*1.244-.018,y*1.244+.018,h-.55,h-.113,trim);
                        body.Box(-.525,-.052,y*1.244-.026,y*1.244+.026,h-.517,h-.147,paint);
                    }
                    if(t=="amd"||t=="ab41"){
                        double yy=s*b*(t=="amd"?.86:.92);
                        body.Box(-.54,.15,yy-.023,yy+.023,.917,1.36,trim);
                        body.Box(-.508,.12,yy-.03,yy+.03,.944,1.331,paint);
                        Rivets(body,P(-.475,yy+s*.03,1.273),P(.09,yy+s*.03,1.273),6);
                        for(int j=0;j<7;j++){
                            double pos=-a*(.79-j*.039);
                            body.Box(pos,pos+.044,y-.017,y+.017,.904,1.147,trim);
                        }
                    }
                }
                if(t is "m13" or "m14"){
                    double xx=a*(t=="churchill"?.588:.463);
                    body.Ball(P(xx,.363,h-.221),P(.202,.21,.17),16,trim);
                    foreach(double y in t=="churchill"?new[]{.362}:new[]{.301,.426})body.Rod(P(xx,y,h-.221),P(xx+.533,y,h-.221),.029,Steel);
                }
                if(t is "a9" or "crusader")foreach(int s in signs){
                    if(t=="crusader"&&s<0)continue;
                    double z=t=="a9"?1.313:1.116;
                    body.Rod(P(a*.511,s*.573,z),P(a*.511,s*.573,z+.454),.354,paint,18);
                    body.Rod(P(a*.511,s*.573,z+.253),P(a*.806,s*.573,z+.253),.027,Steel);
                }
            }
        }
        if(!matilda)foreach(int s in signs){
            double y=s*b*.577,z=utility?(t=="spa"?.766:1.048):churchill?1.214:t=="ft"?.971:h*.68;
            double xx=utility?a*.939:churchill?a*.739:a*.792;
            body.Rod(P(xx,y,z),P(xx-.19,0,z-.192),.024,trim);
            body.Rod(P(xx-.125,y*.94,z-.166),P(xx,y,z+.055),.022,Steel);
            body.Rod(P(xx-.075,y,z+.055),P(xx+.074,y,z+.055),.088,trim);
            body.Rod(P(xx+.074,y,z+.055),P(xx+.084,y,z+.055),.071,White);
        }
        if(british){
            // Separate armoured noses and driver's stations, above the existing lower hull.
            if(churchill){
                body.Extrude(new[]{V(1.08,1.02),V(2.63,.77),V(2.93,1.02),V(2.85,1.22),V(2.19,1.24),V(2.13,1.65),V(1.08,1.657)},-.985,.985,paint,.024);
                Visor(2.22,-.407,1.431,.251);
                body.Box(2.119,2.198,.062,.791,1.249,1.613,trim);
                body.Ball(P(2.215,.429,1.423),P(.241,.262,.193),16,paint);
                body.Rod(P(2.32,.429,1.423),P(2.94,.429,1.423),.041,Steel,12);
                foreach(int s in signs){
                    double y=tc*s;
                    for(int j=-3;j<=3;j++){
                        double xx=j*.88;
                        body.Box(xx-.433,xx+.433,y-.289,y+.289,1.718,1.757,paint);
                        body.Box(xx-.425,xx+.425,y+s*.278-.014,y+s*.278+.014,1.632,1.759,trim);
                        Rivets(body,P(xx-.361,y+s*.299,1.693),P(xx+.361,y+s*.299,1.693),3,.013);
                    }
                    for(int j=0;j<8;j++){
                        Vector2 S(int i,double radius)=>V(3.156+radius*Math.Sin(i*.19),1.21+radius*Math.Cos(i*.19));
                        body.Extrude(new[]{S(j,.527),S(j+1,.527),S(j+1,.564),S(j,.564)},y-.289,y+.289,paint,.003);
                    }
                    body.Box(-2.286,-1.22,y+s*.206-.161,y+s*.206+.161,.816,1.51,trim);
                    for(int j=0;j<10;j++)body.Box(-2.251,-1.246,y+s*.332-.06,y+s*.332+.06,.886+j*.058,.912+j*.058,paint,.004);
                    Bin(body,-2.403,y,1.76,.466,.221,.229,trim);
                    body.Box(-.36,.398,s*(b+.084)-.019,s*(b+.084)+.019,.715,1.439,paint);
                    foreach(double xx in new[]{-.33,.31})body.Rod(P(xx,s*(b+.099),1.027),P(xx,s*(b+.099),1.257),.033,Steel);
                    Rivets(body,P(-.306,s*(b+.106),.78),P(.323,s*(b+.106),.78),7);
                    body.Rod(P(-3.22,s*.61,1.592),P(-1.76,s*.61,1.592),.092,oxide,16);
                    TowEyes(2.91,s*.785,1.033);
                    Optic(body,1.798,s*.463,1.65);
                }
            }else if(val||matilda){
                double nose=matilda?2.49:2.54;
                body.Extrude(new[]{V(.71,1.04),V(nose,.814),V(nose,.946),V(1.626,1.204),V(1.342,h+.051),V(.735,h+.051)},-.408,.408,paint,.041);
                if(matilda)body.Ball(P(1.357,0,1.252),P(.471,.422,.364),18,paint);
                Visor(matilda?1.688:1.574,0,matilda?1.38:1.266,.204);
                Optic(body,1.117,0,h+.042);
                foreach(int s in signs){
                    double y=s*tc;
                    body.Extrude(new[]{V(1.107,.853),V(nose,.781),V(nose,.924),V(1.26,1.293)},Math.Min(s*.34,s*.926),Math.Max(s*.34,s*.926),paint);
                    if(matilda){
                        body.Extrude(new[]{V(1.526,1.262),V(2.504,.926),V(2.641,1.014),V(2.373,1.385),V(1.512,1.402)},y-.231,y+.231,paint);
                        body.Rod(P(2.284,y,1.278),P(2.534,y,1.278),.115,trim,16);
                        body.Rod(P(2.534,y,1.278),P(2.548,y,1.278),.083,glass,16);
                    }else{
                        body.Box(-2.327,2.303,y-.234,y+.234,1.109,1.165,paint);
                        Bin(body,-1.515,y,1.166,.697,.202,.248,trim);
                        Bin(body,-.32,y,1.166,.449,.205,.193,paint);
                        Stow(.58,y,1.276,.397);
                        body.Rod(P(-2.481,-.86,1.28),P(-2.481,.86,1.28),.22,trim,20);
                        body.Rod(P(-2.481,s*.534,1.28),P(-2.481,s*.588,1.28),.228,Steel,20);
                    }
                    TowEyes(nose,s*.692,.865);
                    Rivets(body,P(1.412,s*.854,1.244),P(2.322,s*.854,.975),9);
                }
            }else if(cruiser){
                body.Extrude(new[]{V(1.149,1.037),V(2.016,1.04),V(1.848,1.476),V(1.216,1.476)},-.924,-.212,paint);
                Visor(1.942,-.564,1.319,.219);
                Optic(body,1.556,-.51,1.47);
                foreach(int s in signs){
                    double yy=s*(b+.033);
                    for(int j=-2;j<=2;j++){
                        double xx=j*1.018;
                        body.Extrude(new[]{V(xx-.502,j==-2?.97:.715),V(xx+.504,j==2?.989:.715),V(xx+.504,1.168),V(xx-.502,1.168)},yy-.016,yy+.016,paint,.004);
                        Rivets(body,P(xx-.443,yy+s*.016,1.104),P(xx+.443,yy+s*.016,1.104),5,.013);
                    }
                    Bin(body,-1.646,s*tc,1.181,.674,.2,.209,paint);
                    TowEyes(2.867,s*.748,.79);
                }
                body.Rod(P(-2.767,-.815,1.126),P(-2.767,.815,1.126),.218,paint,24);
                foreach(int s in signs)body.Rod(P(-2.767,s*.548,1.126),P(-2.767,s*.615,1.126),.229,trim,22);
            }else if(t=="a9"){
                body.Box(.819,1.835,-.311,.311,1.254,1.788,paint);
                Visor(1.835,0,1.565,.244);
                foreach(int s in signs){
                    body.Rod(P(1.48,s*.624,1.72),P(1.48,s*.624,1.803),.322,trim,20);
                    Grab(body,1.511,s*.624,1.803);
                    Bin(body,-1.7,tc*s,1.161,.712,.18,.243,paint);
                    TowEyes(2.752,s*.565,.822);
                }
            }else{
                body.Box(.49,.991,-.659,-.05,1.071,1.472,paint);
                Visor(.989,-.349,1.314,.222);
                for(int j=0;j<8;j++)body.Box(.451+j*.093,.49+j*.093,.112,.63,1.159,1.404-j*.026,trim);
                Bin(body,-1.283,tc,1.151,.331,.156,.246,paint);
            }
        }
        if(Tracked&&barrel>0){
            double z=t switch{"ft"=>.949,"churchill"=>1.552,"s35"=>1.281,"m13" or "m14"=>1.162,"matilda"=>1.346,"val"=>1.208,"a9"=>1.307,"light"=>1.186,"crusader"=>1.194,_=>1.138};
            foreach(int s in signs){
                double y=b*.289*s;
                body.Box(-a*.787,-a*.477,y-b*.226,y+b*.226,z-.053,z+.034,trim);
                body.Box(-a*.761,-a*.503,y-b*.207,y+b*.207,z+.032,z+.042,shade);
                for(int j=0;j<11;j++){
                    double xx=-a*(.749-j*.0231);
                    body.Box(xx,xx+.024,y-b*.203,y+b*.203,z+.04,z+.064,paint,.004);
                }
                Grab(body,-a*.454,y,z+.004);
                if(!uk){
                    double u=t=="ft"?.698:t=="s35"?1.218:1.142;
                    if(t!="ft"&&t!="m13"){
                        Bin(body,-a*.632,tc*s,u,.303,.14,.173,trim);
                        Stow(-a*.281,tc*s,u+.119,.289);
                    }
                    TowEyes(a*.947,s*b*.427,t=="ft"?.715:h*.521);
                }
            }
        }
        if(cast){
            double q=t=="s35"?1.26:t=="h35"?1.002:.938;
            double z=h-.206;
            body.Ball(P(q-.145,-.237,z-.012),P(.311,.296,.274),16,paint);
            Visor(q+.105,-.236,z+.037,.168);
            foreach(int side in signs){
                double y=b*side*.529;
                body.Rod(P(q+.19,y,h-.4),P(q+.184,y*.88,h-.171),.017,trim);
                body.Rod(P(q+.184,y*.88,h-.171),P(q+.326,y*.851,h-.199),.017,trim);
                body.Rod(P(q+.326,y*.851,h-.199),P(q+.47,y*.872,h-.443),.017,trim);
                if(t=="s35"){
                    double outer=(b+.062)*side;
                    for(int j=0;j<4;j++){
                        double xx=-1.61+j*1.056;
                        body.Box(xx-.486,xx+.486,outer-.018,outer+.018,.571,1.142,paint);
                        Rivets(body,P(xx-.408,outer+.024*side,1.056),P(xx+.408,outer+.024*side,1.056),5);
                        body.Rod(P(xx-.176,outer+.021*side,1.114),P(xx+.153,outer+.021*side,1.114),.023,trim);
                    }
                }
            }
        }
        if(t is "m13" or "m14"){

            double xx=1.179;
            Visor(xx,-.347,1.396,.189);
            double nose=1.851;
            double low=1.008;
            foreach(int side in signs){
                double yy=side*(.457);
                int n=body.Count;
                body.Box(-.226,.226,-.15,.15,0,.024,trim,.004);
                body.Box(-.209,.209,-.136,.136,.022,.039,paint,.003);
                body.Rod(P(-.16,-.128,.039),P(-.16,.128,.039),.017,Steel);
                Grab(body,.14,0,.039,.052);
                body.Transform(n,new Transform3D(new Basis(Vector3.Back,-.262f),P(nose,yy,low)));
                {
                    for(int g=-1;g<=1;g+=2){
                        double mid=g*a*.404;
                        for(int i=0;i<5;i++){
                            double q=.514-i*.048;
                            double z=.663+i*.026;
                            body.Rod(P(mid-q,side*(b+.026),z+.057),P(mid,side*(b+.026),z),.019,trim);
                            body.Rod(P(mid,side*(b+.026),z),P(mid+q,side*(b+.026),z+.057),.019,trim);
                        }
                        body.Rod(P(mid,side*(b+.066),.692),P(mid,side*tc,.692),.087,paint);
                        foreach(int g2 in signs)body.Rod(P(mid+.449*g2,side*b,.625),P(mid+.473*g2,side*b,.756),.036,Steel);
                    }
                    Rivets(body,P(1.324,side*.756,1.139),P(2.253,side*.659,.911),9,.021);
                    Rivets(body,P(-.769,side*.868,1.459),P(.982,side*.868,1.459),14,.019);
                    if(t=="m13")body.Rod(P(-1.633,side*.914,1.202),P(-.824,side*.914,1.234),.082,oxide);
                }
            }
        }
        Hook=P(-a,0,.55);
        body.Rod(P(-a+.014,0,.55),P(-a*.64,0,.79),.052,Steel);
        Inst(1,body,mat);
        if(barrel==0)return true;
        double height=t switch{"crusader"=>.61,"ft"=>.587,"light"=>.657,"val"=>.69,"s35"=>.722,"a9"=>.817,"ab41"=>.632,"m13" or "m14"=>.651,_=>.76};
        if(HasTurret){
            TurretPos=P(x,0,h);
            turret.Rod(P(0,0,-.025),P(0,0,.09),r*.79,Steel,32);
            if(british){
                // Half outlines in plan. Front is positive X. Layers have separate centres.
                (double u,double v)[] path=t switch{
                    "churchill"=>new[]{(-1.12,.42),(-.97,.707),(-.729,.835),(-.224,.878),(.265,.839),(.72,.708),(.923,.501),(.97,.298)},
                    "val"=>new[]{(-1.025,.478),(-.883,.696),(-.55,.913),(-.245,.97),(.285,.96),(.661,.785),(.867,.554),(.982,.437)},
                    "crusader"=>new[]{(-1.256,.723),(-.747,1.018),(.427,1.018),(1.102,.519),(1.102,.312)},
                    "a9"=>new[]{(-1.1,.78),(.405,.78),(.979,.47)},
                    "light"=>new[]{(-1.173,.721),(-.527,.962),(.411,.939),(.942,.562)},
                    _=>new[]{(-1.05,.451),(-.844,.726),(-.426,.937),(-.116,.98),(.293,.966),(.687,.819),(.965,.55),(1.024,.287)}
                };
                Vector3[]? last=null;
                void Ring(double z,double scale,double offset,bool cap=false){
                    int n=path.Length;
                    var row=new Vector3[n*2];
                    for(int i=0;i<n;i++)foreach(int s in signs)
                        row[s<0?i:2*n-i-1]=P(r*path[i].u*scale+offset,r*path[i].v*scale*s,z);
                    for(int i=0;i<row.Length;i++){
                        int j=(i+1)%row.Length;
                        if(last!=null)turret.Quad(last[i],last[j],row[j],row[i],(row[i]+row[j])*.5f-P(offset,0,z),paint);
                        if(cap)turret.Tri(row[i],row[j],P(offset,0,z),Vector3.Up,paint);
                    }
                    last=row;
                }
                if(cruiser){
                    Ring(.048,.815,0); Ring(.204,1,0);Ring(.239,1,0); Ring(height-.034,.71,-.098);Ring(height,.676,-.112,true);
                }else if(churchill||matilda){
                    Ring(.052,.879,0);Ring(.114,.984,0);Ring(.225,1,0);Ring(height-.146,.948,-.043);Ring(height-.058,.879,-.052);Ring(height,.742,-.073,true);
                }else{
                    Ring(.045,.917,0);Ring(.102,1,0);Ring(height-.052,t=="light"?.852:.98,0);Ring(height,t=="light"?.816:.944,0,true);
                }
                switch(t){
                    case "churchill":
                        Bin(turret,-1.175,0,.168,.239,.657,.393,trim);
                        turret.Box(.748,.972,-.523,.511,.128,.638,trim);
                        turret.Box(-.681,-.168,-.589,-.128,height-.019,height+.035,paint);
                        Grab(turret,-.431,-.311,height+.034);
                        break;
                    case "val":
                        turret.Box(-1.066,-.569,-.46,.46,.116,.621,paint,.035);
                        Bin(turret,-1.125,0,.206,.144,.439,.309,trim);
                        turret.Box(.548,.852,-.444,.451,.113,.609,trim);
                        break;
                    case "crusader":
                        Bin(turret,-1.217,0,.238,.211,.669,.296,trim);
                        turret.Box(-.49,.126,-.554,.515,height-.021,height+.023,trim);
                        foreach(int s in signs)turret.Box(-.451,.111,s*.246-.229,s*.246+.229,height+.023,height+.049,paint);
                        break;
                    case "light":
                        Bin(turret,-.776,0,.138,.193,.458,.414,paint);
                        break;
                    case "a9":
                        turret.Box(-1.28,-.863,-.589,.589,.179,.73,paint);
                        Bin(turret,-1.351,0,.241,.144,.513,.362,trim);
                        break;
                    case "matilda":
                        turret.Box(-.576,.302,-.511,.502,height-.017,height+.029,trim);
                        turret.Box(-.53,.253,-.492,-.069,height+.029,height+.048,paint);
                        Grab(turret,-.277,-.251,height+.05);
                        break;
                }
                foreach(int s in signs){
                    double y=r*s*(t switch{"churchill"=>.838,"light"=>.88,"a9"=>.784,"crusader"=>.926,_=>.944});
                    double cz=cruiser?.27:height*.5;
                    if(!cruiser){
                        turret.Box(-.252,.169,Math.Min(y*.751,y+s*.025),Math.Max(y*.751,y+s*.025),cz-.101,cz+.117,trim);
                        turret.Box(-.208,.132,y-.029,y+.029,cz-.076,cz+.091,White,.003);
                        turret.Box(-.083,.008,y-.032,y+.032,cz-.076,cz+.091,C("9b3423"),.002);
                    }else{
                        turret.Rod(P(-.484,y,.278),P(.308,y,.278),.021,Steel,8);
                        foreach(double xx in new[]{-.46,-.112,.271})
                            turret.Rod(P(xx,y,.28),P(xx,y*.816,.389),.018,trim,6);
                    }
                    if(val||t=="a9"||t=="light")Rivets(turret,P(-r*.46,y*.997,.139),P(r*.274,y*.997,.139),7,.014);
                    if(t!="light"){
                        for(int j=0;j<2;j++){
                            double baseX=cruiser?.226:.205;
                            turret.Rod(P(baseX,y*.904,cz-.1+j*.112),P(baseX+.183,y*.977,cz+.082+j*.112),.048,trim,12);
                            turret.Rod(P(baseX+.179,y*.976,cz+.08+j*.112),P(baseX+.191,y*.979,cz+.09+j*.112),.034,Dark,10);
                        }
                    }
                }
                double hatchX=t=="light"?-.099:-.213;
                double hatchY=t=="light"?0:.241;
                if(!cruiser){
                    double dh=val?.086:t=="light"?.224:matilda?.203:.158;
                    Drum(turret,hatchX,hatchY,height-.01,t=="light"?.257:.271,dh);
                    Hatch=P(hatchX,hatchY,height+dh);
                }else{
                    Grab(turret,-.217,.301,height+.051);Hatch=P(-.216,.218,height+.046);
                }
                Optic(turret,.211,-.237,height-.005);
                if(!cruiser&&t!="light")Optic(turret,.219,.191,height);
                double ar=-r*.565;
                turret.Rod(P(ar,-.108,height-.137),P(ar,-.108,height+.105),.036,Steel);
                turret.Rod(P(ar,-.108,height+.1),P(ar-.163,-.108,height+1.228),.007,Steel,6);
                GunPos=P(r*(cruiser?.949:churchill?.866:.924),-.058,height*(cruiser?.513:.498));
            }else if(cast){
                double over=t=="s35"?.118:.071;
                turret.Ovals(new (double,double,double,double)[]{
                    (.047,r*.896,r*.834,0),(.097,r*1.058,r*.968,-.032),
                    (.161,r*1.061,r*.964,-.032),(.217,r*1.055,r*.95,-.033),
                    (height-.146,r*.912,r*.837,-.057),(height-.084,r*.863,r*.803,-.062),
                    (height-.031,r*.752,r*.733,-.071),(height,r*.68,r*.668,-.072),(height,.01,.01,-.072)},28,paint);
                turret.Box(-r-.077,-r+.173,-.264,.264,.109,height-.14,trim,.044);
                turret.Box(-r-.113,-r+.012,-.22,.22,.164,height-.188,paint,.024);
                foreach(int s in signs){
                    double yy=s*r*.849;
                    turret.Box(-.162,.149,Math.Min(yy*.845,yy+s*.04),Math.Max(yy*.845,yy+s*.04),height*.537,height*.775,trim);
                    turret.Box(-.118,.105,yy-.048,yy+.048,height*.601,height*.664,Dark,.003);
                    turret.Box(-.171,.138,yy-.066,yy+.066,height*.687,height*.746,paint,.006);
                    turret.Rod(P(-.348,yy*.976,.252),P(-.198,yy*1.051,.266),.014,Steel);
                    turret.Rod(P(-.198,yy*1.051,.266),P(.21,yy*1.048,.266),.014,Steel);
                    turret.Rod(P(.21,yy*1.048,.266),P(.32,yy*.923,.252),.014,Steel);
                }
                double hatch=-r*.277;
                turret.Lathe(P(hatch,0,height-.028),Vector3.Up,new (double,double)[]{(.001,0),(.283,0),(.291,.061),(.263,.078),(.26,.137),(.233,.194),(.171,.226),(.01,.244)},22,paint);
                foreach(int side in signs){
                    turret.Box(hatch-.092,hatch+.093,side*.248-.022,side*.248+.022,height+.048,height+.109,Dark,.003);
                    turret.Box(hatch-.103,hatch+.108,side*.242-.027,side*.242+.027,height+.11,height+.138,trim,.004);
                }
                turret.Box(hatch+.222,hatch+.272,-.093,.093,height+.048,height+.102,Dark);
                Hatch=P(hatch,0,height+.05);
                if(t=="s35")turret.Rod(P(-.432,-.373,.511),P(-.581,-.373,1.726),.009,Steel,6);
                GunPos=P(r*.927,over,height*.473);
            }else if(t is "m13" or "m14" or "ab41"){
                bool car=t=="ab41";
                turret.Loft(new[]{V(-r,-r*.325),V(-r*.85,-r*.622),V(-r*.573,-r*.827),V(-r*.303,-r*.91),V(.36*r,-r*.91),V(r,-r*.571),V(r,r*.571),V(.36*r,r*.91),V(-r*.303,r*.91),V(-r*.573,r*.827),V(-r*.85,r*.622),V(-r,r*.325)},.056,height,.876,paint,.021);
                foreach(int s in signs){
                    double yy=s*r*.849;
                    Rivets(turret,P(-r*.277,s*r*.909,.089),P(.346*r,s*r*.909,.089),6);
                    Rivets(turret,P(-r*.217,s*r*.815,height-.067),P(.281*r,s*r*.815,height-.067),6);
                    turret.Box(-.19,.175,yy-.022,yy+.022,.167,.384,C("953d28"));
                    turret.Box(-.056,.009,yy-.026,yy+.026,.168,.382,White);
                    turret.Box(-.119,.096,yy-.018,yy+.018,.425,.51,trim);
                    turret.Box(-.081,.064,yy-.023,yy+.023,.451,.478,Dark,.002);
                    turret.Box(-.418,.207,s*.161-.147,s*.161+.147,height-.015,height+.036,trim);
                    Grab(turret,-.142,s*.122,height+.036,.059);
                    for(int j=0;j<2;j++)turret.Rod(P(-.35+j*.321,s*.298,height+.044),P(-.27+j*.321,s*.298,height+.044),.024,Steel);
                }
                Optic(turret,.285,.221,height-.017);
                turret.Rod(P(-.298,-.327,height-.044),P(-.344,-.327,height+.169),.023,trim);
                if(car||t=="m14")turret.Rod(P(-.344,-.327,height+.155),P(-.614,-.327,height+1.46),.008,Steel,6);
                Hatch=P(-.165,0,height+.03);
                GunPos=P(r*.927,.037,height*.459);
            }else{
                bool ft=t=="ft";
                double w=r*.909;
                turret.Loft(new[]{V(-r*.995,-w*.373),V(-r*.51,-w),V(r*.489,-w),V(r,-w*.544),V(r,w*.544),V(r*.489,w),V(-r*.51,w),V(-r*.995,w*.373)},.057,height,ft?.81:.851,paint);
                foreach(int s in signs){
                    Rivets(turret,P(-r*.433,s*w,.096),P(r*.429,s*w,.096),7);
                    Rivets(turret,P(-r*.366,s*w*.858,height-.058),P(r*.357,s*w*.858,height-.058),7);
                    turret.Box(-.145,.146,s*w*.921-.036,s*w*.921+.036,.291,.412,trim);
                    turret.Box(-.088,.083,s*w*.921-.044,s*w*.921+.044,.322,.357,Dark,.002);
                }
                if(ft)Drum(turret,-.081,0,height-.023,.206,.214);
                else{
                    Bin(turret,-.721,0,.162,.132,.247,.378,paint);
                    Grab(turret,-.135,0,height);
                    Optic(turret,.208,.182,height);
                    turret.Rod(P(-.431,-.286,height-.079),P(-.534,-.286,height+1.234),.009,Steel);
                }
                Hatch=P(-.1,0,height+.02);
                GunPos=P(r*.908,0,height*.53);
            }
            // Correct the turret shell above the ring, including cupola. Keep traverse and road wheels circular.
            float shell=t switch{
                "churchill"=>.839f,"crusader"=>1.127f,"matilda"=>.909f,"a9"=>.889f,
                "light"=>.893f,"ft"=>.955f,"r35"=>.799f,"r40"=>.779f,"h35"=>.84f,
                "s35"=>1.076f,"amd"=>.864f,"m13" or "m14"=>.957f,"ab41"=>1.077f,_=>1f
            };
            turret.Transform(0,new Transform3D(Basis.Identity.Scaled(new Vector3(1,shell,1)),Vector3.Zero));
            GunPos.Y*=shell; Hatch.Y*=shell;
            Inst(2,turret,mat);
        } else GunPos=P(a*.59,.18,h+.24);
        GunHeight=TurretPos.Y+GunPos.Y;
        if(british){
            double rad=t=="light"?.022:.034;
            double w=t=="light"?.236:cruiser?.405:churchill?.423:.336;
            double z=cruiser?.187:t=="light"?.171:.237;
            gun.Rod(P(-.036,-w,0),P(-.036,w,0),z,trim,24);
            gun.Box(-.091,.154,-w+.044,w-.044,-z+.033,z-.018,paint,.029);
            gun.Box(.145,.181,-w+.081,w-.081,-z+.057,z-.047,trim,.009);
            foreach(int s in signs)Rivets(gun,P(.179,-w+.108,s*(z-.082)),P(.179,w-.108,s*(z-.082)),5,.014);
            double end=barrel+.21;
            gun.Lathe(Vector3.Zero,Vector3.Right,new (double,double)[]{
                (0,.165),(.121,.165),(.113,.223),(.094,.247),(.084,.311),(.074,.322),(.074,.411),
                (rad*1.21,.428),(rad,end-.084),(rad*1.14,end-.061),(rad*1.14,end),(rad*.68,end),(rad*.68,end-.099),(0,end-.099)},18,paint);
            gun.Rod(P(end-.098,0,0),P(end-.089,0,0),rad*.66,Dark,16);
            gun.Rod(P(.177,.161,0),P(.322,.161,0),.054,Steel,14);
            gun.Rod(P(.301,.161,0),P(t=="light"?.664:.551,.161,0),.022,Steel,12);
            gun.Rod(P(.171,-.169,.046),P(.201,-.169,.046),.034,Dark);
        }else{
        double cal=t is "amd" or "ab41"?.026:barrel>.8?.043:.033;
        if(cast){
            gun.Rod(P(.016,-.286,0),P(.016,.196,0),.194,paint,20);
            gun.Box(-.088,.153,-.319,.194,-.141,.162,paint,.026);
            gun.Rod(P(.134,-.173,0),P(.252,-.173,0),.069,trim,12);
            gun.Rod(P(.161,0,0),P(.238,0,0),.126,trim,18);
        }
        else if(t is "m13" or "m14" or "ab41") {
            gun.Rod(P(.044,-.271,0),P(.044,.271,0),.215,paint,18);
            Rivets(gun,P(.192,-.224,.149),P(.192,.224,.149),5);
        }else gun.Box(-.17,.18,-.214,.214,-.147,.153,paint,.036);
        gun.Rod(P(.12,0,0),P(.26,0,0),cal*1.89,trim,18);
        gun.Rod(P(.22,0,0),P(.2+barrel,0,0),cal,paint,16,cal*.78);
        gun.Rod(P(.2+barrel,0,0),P(.209+barrel,0,0),cal*.61,Dark,14);
        if(HasTurret&&t!="ft")gun.Rod(P(.016,-.171,0),P(.55,-.171,0),.024,Steel);

        }
        Muzzle=P(.21+barrel,0,0); MuzzleX=GunPos.X+Muzzle.X;
        Inst(3,gun,mat);
        return true;
    }
    // CV 35. X forward, lateral positive to driver's right, vertical in metres.
    // Armour plates, two three-wheel bogies and rear independent roller.
    void Cvl35()
    {
        Half=1.575f; Wide=.71f; Rear=-Half; HalfTrack=.605f; Tracked=true;
        var m=new MeshKit();
        var g=new MeshKit();
        var coat=Ground.Mat(.48f,.18f);
        Color Col(string code)=>Color.FromHtml(code).SrgbToLinear();
        Color olive=Col("565f39"), edge=Col("39432b"), iron=Col("403e37"), enamel=Col("656d45"),rim=Col("999b7c");
        var metal=Ground.Mat(.35f,.27f);
        static Vector2 V(double x,double z)=>new((float)x,(float)z);
        void Bolts(Vector3 a,Vector3 b,int num){
            for(int j=0;j<=num;j++)m.Ball(a.Lerp(b,j/(float)num),P(.013,.013,.013),7,edge);
        }
        void Stud(MeshKit k,Vector3 p,Vector3 normal,double r=.011){
            k.Rod(p-normal*.003f,p+normal*.004f,r*1.18,edge,10);
            k.Rod(p+normal*.004f,p+normal*.013f,r,olive,6);
        }
        // The upper side plate continues forward past the front of the crew compartment.
        m.Extrude(new[]{V(-1.461,.404),V(-1.13,.25),V(1.197,.25),V(1.504,.346),V(1.504,.607),V(-1.461,.68)},-.494,.494,edge);
        m.Extrude(new[]{V(-1.446,.62),V(1.503,.581),V(1.507,.641),V(.883,.762),V(.314,.977),V(-.804,.962),V(-.948,.863),V(-1.439,.85)},-.506,.506,olive,.009);
        m.Extrude(new[]{V(-1.38,.717),V(.924,.717),V(.87,.765),V(.31,.981),V(-.824,.965),V(-.91,.859),V(-1.38,.843)},-.661,.661,olive,.005);
        var baseRow=new[]{P(-.88,-.66,.93),P(.324,-.66,.973),P(.324,.66,.973),P(-.88,.66,.93)};
        var roofRow=new[]{P(-.732,-.611,1.226),P(.254,-.611,1.226),P(.254,.611,1.226),P(-.732,.611,1.226)};
        for(int i=0;i<4;i++){
            int j=(i+1)%4;
            var a=baseRow[i];var b=baseRow[j];var c=roofRow[j];var d=roofRow[i];
            m.Quad(a,b,c,d,(a+b+c+d)*.25f-P(-.21,0,1.079),olive);
            m.Tri(d,c,P(-.18,0,1.226),Vector3.Up,olive);
            m.Rod(c,d,.005,edge,6);
            Bolts(a.Lerp(d,.09f),b.Lerp(c,.09f),11);
            Bolts(a.Lerp(d,.904f),b.Lerp(c,.904f),11);
            if(i%2==0){
                Bolts(a.Lerp(b,.048f),d.Lerp(c,.048f),4);
                Bolts(a.Lerp(b,.948f),d.Lerp(c,.948f),4);
            }
        }
        // Transverse joints of the glacis and bolted nose.
        void Sheet(double x0,double h0,double x1,double h1,double w){
            double len=Math.Sqrt(Math.Pow(x1-x0,2)+Math.Pow(h1-h0,2));
            int from=m.Count;
            m.Box(0,len,-w,w,-.017,.008,olive,.003);
            for(int j=-4;j<=4;j++)Stud(m,P(.026,j*w*.218,.009),Vector3.Up,.009);
            m.Transform(from,new Transform3D(new Basis(Vector3.Back,(float)Math.Atan2(h1-h0,x1-x0)),P(x0,0,h0)));
        }
        Sheet(.312,.984,.884,.768,.598);
        Sheet(.883,.767,1.274,.691,.517);
        Sheet(1.277,.688,1.461,.652,.506);
        m.Box(1.474,1.51,-.491,.491,.34,.609,olive,.004);
        m.Extrude(new[]{V(1.438,.594),V(1.51,.58),V(1.511,.61),V(1.461,.66)},-.491,.491,enamel,.004);
        for(int j=-4;j<=4;j++){
            Stud(m,P(1.51,j*.109,.377),Vector3.Right);
            Stud(m,P(1.51,j*.109,.571),Vector3.Right);
        }
        m.Box(1.51,1.522,-.076,.076,.409,.535,edge);
        m.Lathe(P(1.541,0,.475),Vector3.Up,new (double,double)[]{(.02,-.012),(.033,-.012),(.033,.012),(.02,.012),(.02,-.012)},20,Steel);
        m.Rod(P(1.505,0,.475),P(1.528,0,.475),.024,Steel);
        m.Rod(P(.941,-.377,.755),P(.941,-.377,.781),.061,edge,18);
        m.Rod(P(.941,-.377,.781),P(.941,-.377,.79),.049,olive,18);
        foreach(int s in new[]{-1,1}){
            double y=s*.299;
            m.Box(-.596,.181,y-.261,y+.261,1.221,1.235,edge,.004);
            m.Box(-.584,.176,y-.253,y+.253,1.235,1.248,olive,.004);
            foreach(double u in new[]{-.473,-.029})m.Rod(P(u,s*.547,1.25),P(u+.101,s*.547,1.25),.015,edge,10);
            m.Box(.021,.096,y-.053,y+.053,1.244,1.269,edge);
            m.Box(.013,.104,y-.058,y+.058,1.268,1.28,olive,.003);
            // Side shutter and armoured skirt.
            m.Box(-.214,.042,s*.636-.017,s*.636+.017,1.036,1.084,edge,.003);
            m.Box(-.202,-.008,s*.639-.019,s*.639+.019,1.047,1.094,olive,.003);
            m.Box(-.241,-.197,s*.642-.023,s*.642+.023,1.049,1.084,Dark,.002);
            Bolts(P(-.822,s*.661,.924),P(.279,s*.661,.951),11);
            Bolts(P(-.85,s*.661,.754),P(.805,s*.661,.754),14);
            Bolts(P(.335,s*.661,.953),P(.789,s*.661,.788),6);
            for(int j=0;j<5;j++)Stud(m,P(.802-.105*j,s*.563,.812+.0396*j),Vector3.Up);
            m.Box(-1.39,-.854,s*.607-.057,s*.607+.057,.712,.898,olive,.008);
            m.Box(-1.394,-.861,s*.604-.061,s*.604+.061,.892,.917,edge);
            m.Box(-1.356,-.967,y-.177,y+.177,.858,.876,edge);
            for(int j=0;j<8;j++){
                double q=-1.342+j*.048;
                m.Box(q,q+.021,y-.162,y+.162,.872,.898,olive,.003);
            }
            m.Rod(P(-1.265,s*.578,.986),P(-1.482,s*.578,.986),.071,Col("655140"),16);
            m.Rod(P(-1.486,s*.578,.986),P(-1.565,s*.578,.996),.033,Steel);
            foreach(double q in new[]{-1.455,-1.306})m.Rod(P(q,s*.578,.986),P(q+.017,s*.578,.986),.076,edge);
            // Rolled sheet fender with camber and a turned-down leading edge.
            var top=new System.Collections.Generic.List<Vector3[]>();
            var bottom=new System.Collections.Generic.List<Vector3[]>();
            for(int j=0;j<=28;j++){
                double t=j/28.0,x=.107+1.424*t;
                double z=.752-.029*t-.086*Math.Pow(Math.Max(0,(t-.839)/.161),2);
                Vector3[] strip=new Vector3[11],inner=new Vector3[11];
                for(int k=0;k<=10;k++){
                    double f=k/10.0;
                    strip[k]=P(x,s*(.487+.223*f),z+.025*Math.Sin(f*Math.PI)-.017*Math.Pow(f,6));
                    inner[k]=strip[k]+Vector3.Down*.011f;
                }
                top.Add(strip);bottom.Add(inner);
                if(j>0)foreach(int k in new[]{0,10})m.Quad(top[j-1][k],strip[k],inner[k],bottom[j-1][k],P(0,k==0?-s:s,0),edge);
            }
            m.Skin(top,olive,false,P(.7,s*.596,.3));m.Skin(bottom,edge,false,P(.7,s*.596,1.4));
            for(int j=0;j<10;j++)m.Quad(top[^1][j],top[^1][j+1],bottom[^1][j+1],bottom[^1][j],Vector3.Right,olive);
            // Lamps on the upper front corners.
            double yy=s*.561;
            m.Rod(P(.212,yy,1.126),P(.359,yy,1.126),.042,edge);
            m.Lathe(P(.327,yy,1.126),Vector3.Right,new (double,double)[]{(.001,-.033),(.054,-.011),(.074,.016),(.074,.069),(.058,.075),(.001,.074)},22,olive);
            m.Rod(P(.396,yy,1.126),P(.404,yy,1.126),.067,rim,22);
            m.Ball(P(.401,yy,1.126),P(.016,.059,.059),18,Col("e5e4d9"));
            Stud(m,P(1.363,s*.303,.681),Vector3.Up,.018);
        }
        m.Extrude(new[]{V(.277,1.024),V(.362,1.013),V(.368,1.05),V(.294,1.103)},.014,.477,olive,.004);
        m.Box(.336,.358,.042,.446,1.005,1.03,Dark,.002);
        m.Rod(P(.368,.015,1.045),P(.368,.471,1.045),.011,edge,8);
        Stud(m,P(.331,.062,1.079),Vector3.Up);
        Stud(m,P(.331,.426,1.079),Vector3.Up);
        // Sloped housing and moving paired gun shield.
        m.Extrude(new[]{V(.248,.938),V(.558,.864),V(.637,.942),V(.635,1.087),V(.345,1.206),V(.25,1.193)},-.464,-.018,olive,.012);
        m.Extrude(new[]{V(.331,1.192),V(.649,1.071),V(.652,1.087),V(.348,1.213)},-.455,-.029,enamel,.004);
        m.Box(.606,.643,-.429,-.053,.956,1.08,iron);
        foreach(double y in new[]{-.433,-.05}){
            for(int i=0;i<4;i++)Stud(m,P(.374+.081*i,y,1.202-.033*i),Vector3.Up);
            m.Rod(P(.31,y,.967),P(.31,y,1.192),.018,edge);
        }
        m.Rod(P(.643,-.468,1.087),P(.643,-.012,1.087),.015,edge);
        m.Rod(P(.615,-.45,.947),P(.615,-.036,.947),.015,edge);
        for(int i=0;i<5;i++)Stud(m,P(.609,-.403+.081*i,.924),Vector3.Right);
        GunPos=P(.614,-.24,1.015);
        g.Rod(P(0,-.165,0),P(0,.165,0),.073,olive,16);
        foreach(double y in new[]{-.061,.061}){
            g.Rod(P(.042,y,0),P(.084,y,0),.05,edge,16);
            g.Lathe(P(0,y,0),Vector3.Right,new (double,double)[]{(.001,.062),(.043,.062),(.036,.237),(.036,.28),(.027,.28),(.027,.191),(.001,.191)},18,olive);
            g.Rod(P(.259,y,0),P(.279,y,0),.027,Dark,16);
            g.Lathe(P(.28,y,0),Vector3.Right,new (double,double)[]{(.027,-.004),(.037,-.004),(.037,.001),(.027,.001)},18,rim);
        }
        foreach(double h in new[]{-.023,.023})g.Box(.247,.277,-.051,.051,h-.008,h+.008,olive,.002);
        g.Box(.254,.268,-.008,.008,.028,.066,edge,.002);
        GunHeight=GunPos.Y;Muzzle=P(.281,0,0);MuzzleX=GunPos.X+Muzzle.X;

        void Wheel(double x,double z,double radius,int side,bool drive=false){
            var k=new MeshKit();var axis=P(0,side,0);
            k.Rod(P(0,-.053,0),P(0,.053,0),radius,drive?olive:Rubber,20);
            k.Lathe(Vector3.Zero,axis,new (double,double)[]{(0,.048),(radius*.88,.048),(radius*.88,.064),(radius*.78,.067),(radius*.69,.057),(radius*.46,.057),(radius*.34,.075),(0,.075)},20,olive);
            for(int j=0;j<8;j++){
                double angle=j*Math.PI/4;
                Vector3 Point(double f,double d)=>P(radius*f*Math.Cos(angle),side*d,radius*f*Math.Sin(angle));
                k.Rod(Point(.569,.056),Point(.569,.064),radius*(drive?.124:.055),drive?olive:Steel,7);
            }
            if(drive){
                k.Rod(P(0,side*.064,0),P(0,side*.076,0),radius*.94,olive,32);
                k.Rod(P(0,side*.076,0),P(0,side*.084,0),.076,edge,24);
                k.Rod(P(0,side*.084,0),P(0,side*.099,0),.052,olive,24);
                for(int j=0;j<8;j++){
                    double a=j*Math.PI/4;
                    Stud(k,P(.064*Math.Cos(a),side*.084,.064*Math.Sin(a)),axis,.008);
                }
            }
            if(drive)for(int j=0;j<15;j++){
                int start=k.Count;
                k.Box(-.016,.016,-.044,.044,radius-.011,radius+.014,Steel,.002);
                k.Transform(start,new Transform3D(new Basis(Vector3.Back,(float)(j*Math.Tau/15)),Vector3.Zero));
            }
            Parts.Add(new Part{Parent=4,Mesh=k.Build(metal),Pos=P(x,side*.605,z),Side=side,R=(float)radius});
        }
        foreach(int s in new[]{-1,1}){
            double y=s*.674;
            Wheel(-1.356,.433,.167,s);Wheel(1.273,.414,.241,s,true);
            Wheel(-1.123,.174,.133,s);
            m.Rod(P(-1.356,y,.433),P(-1.123,y,.174),.034,edge);
            m.Rod(P(-1.356,y,.433),P(-.941,y,.442),.033,edge);
            m.Rod(P(1.273,s*.605,.414),P(1.14,0,.424),.112,iron);
            m.Box(-1.185,1.089,s*.595-.041,s*.595+.041,.38,.463,edge);
            m.Box(-1.303,1.149,s*.604-.066,s*.604+.066,.563,.598,Steel);
            // Suspension rail, small lateral box and pin covers.
            m.Extrude(new[]{V(-.976,.281),V(-.819,.228),V(.554,.228),V(.716,.31),V(.646,.359),V(-.921,.362)},y-.017,y+.017,olive,.008);
            m.Box(.182,.991,s*.629-.049,s*.629+.049,.399,.604,edge,.006);
            m.Box(.193,.977,y+.012*s-.014,y+.012*s+.014,.412,.593,olive,.005);
            foreach(double xx in new[]{-.792,-.484,.232,.532,.737})
                m.Rod(P(xx,y,.29),P(xx,s*.705,.29),.034,edge,10);
            foreach(double center in new[]{-.47,.526}){
                double low=center-.314,high=center+.314;
                foreach(double q in new[]{low,center,high}){
                    Wheel(q,.18,.139,s);
                    m.Rod(P(q,y,.18),P(q+(center-q)*.284,y,.329),.028,olive,8);
                    m.Rod(P(q,s*.607,.18),P(q,s*.705,.18),.036,edge);
                }
                m.Extrude(new[]{V(low+.072,.266),V(high-.072,.266),V(high-.063,.337),V(center,.415),V(low+.063,.337)},y-.019,y+.019,olive,.006);
                for(int j=0;j<4;j++){
                    double off=.022*j;
                    foreach(int dx in new[]{-1,1})
                        m.Rod(P(center,y,.41+j*.017),P(center+dx*(.349-off),y,.355+j*.017),.012,edge,6);
                }
                m.Rod(P(center,s*.536,.39),P(center,s*.706,.39),.069,olive,14);
                Bolts(P(low+.104,y+s*.013,.303),P(high-.104,y+s*.013,.303),5);
            }
        }
        void Arc(double x,double z,double r,double start,double stop){
            for(int j=0;j<=16;j++){
                double angle=start+(stop-start)*j/16;
                Loop.Add(V(x+r*Math.Cos(angle),z+r*Math.Sin(angle)));
            }
        }
        Arc(-1.123,.174,.145,-2.43,-Math.PI/2);
        Arc(.84,.18,.151,-Math.PI/2,-.86);
        Arc(1.273,.414,.265,-.86,1.583);
        Arc(-1.356,.433,.188,1.583,3.99);
        for(int j=0;j<Loop.Count;j++)LoopLen+=Loop[j].DistanceTo(Loop[(j+1)%Loop.Count]);
        Links=(int)Math.Round(LoopLen/.087);
        double half=LoopLen/Links*.499;
        var link=new MeshKit();
        link.Box(-half,half,-.087,.087,-.014,.014,iron,.003);
        foreach(int s in new[]{-1,1})link.Box(-half*.96,half*.96,s*.075-.009,s*.075+.009,-.022,.015,Steel,.002);
        link.Box(-.012,.012,-.081,.081,-.029,-.017,Steel,.002);
        link.Rod(P(.031,-.087,0),P(.031,.087,0),.011,Steel,6);
        Link=link.Build(metal);
        Hook=P(-1.481,0,.504);
        m.Rod(P(-1.569,0,.483),P(-1.254,0,.526),.042,Steel);
        Inst(1,m,coat);Inst(3,g,coat);
    }
}
