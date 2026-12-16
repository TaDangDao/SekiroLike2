#if UNITY_EDITOR
using UnityEngine;

namespace SekiroLike.Campaign
{
    internal sealed partial class DuelArenaBaker
    {
        void Bamboo()
        {
            Sky(0xBEE0BC,0x328C91,0xFFF2B5,new Vector4(.35f,.26f,1,.08f),
                0xAFC8C4,0xFFF1B9,1.34f,-46);
            Peaks(0x215951,0,22);
            Ground(0x294C39);
            Floor(0x758054,0x414830,0xB4AB68);
            // Irregular flagstones crossing a mossy clearing.
            for(int i=-5;i<=5;i++)
            for(int j=-1;j<=1;j++)
            {
                var p=new Vector3(j*2.4f+Mathf.Sin(i*.9f)*1.45f,.027f,i*2.36f);
                for(int k=0;k<8;k++)
                    m.Triangle(p,p+Rad(k*45,1.33f),p+Rad((k+1)*45,1.33f),i%2==0?0x8C936F:0x939978);
            }
            Scatter(660,0xCED76A,0x506D42,.23f,.047f);
            for(int i=0;i<156;i++)
            {
                var p=Rad(i*137.5f,R(15,32));
                Shade(p,1.15f,0x193F32);
                float h=R(7,20),w=R(.16f,.39f);
                int stem=i%3==0?0x568641:i%3==1?0x305A43:0x244937;
                m.Box(p.x,0,p.z,w,h,w,stem);
                for(float y=.6f;y<h;y+=1.66f)
                {
                    m.Box(p.x,y,p.z,w+.045f,.085f,w+.045f,0x91AF56);
                    if(y<3.8f && i%5!=0) continue;
                    var shoot=p+Up(y);
                    float ang=R(0,360);
                    for(int k=-1;k<=1;k++)
                    {
                        var tip=shoot+Rad(ang+k*42,R(.7f,2.4f),R(-.6f,.74f));
                        var blade=Rad(ang+90,.24f);
                        m.Quad(shoot,Vector3.Lerp(shoot,tip,.4f)+blade+Up(.24f),tip,
                            Vector3.Lerp(shoot,tip,.4f)-blade+Up(.19f),k==1?0x9BBF4D:0x387A42);
                    }
                }
                m.Crown(p+Up(h*.76f),R(2,5),2.5f,i%2==0?0x367A4D:0x619938,.45f);
            }
            for(int i=0;i<40;i++)
            {
                var p=Rad(i*9,14.45f);
                if(i%5==0) Lantern(p,0xFFCD56);
                else m.Crown(p,R(.63f,1.3f),R(.3f,.92f),i%2==0?0x416541:0x39524A);
            }
            for(int i=0;i<180;i++)
            {
                var p=Rad(i*137.5f,R(15.45f,28));
                m.Crown(p,R(.6f,1.8f),R(.45f,1.45f),i%3==0?0x6D933F:0x32683E,.38f);
            }
            Weather(0xD6EC62,15,9,1.1f,1.38f,.11f);
        }

        void Highlands()
        {
            Sky(0x9EAFD7,0x24244D,0xE5E5FF,new Vector4(-.44f,.21f,1,.048f),
                0x9CB2D4,0xD9ECFF,1.48f,51);
            Peaks(0x363755,0x979ABD,24);
            Floor(0x525976,0x222640,0x9A96C6);
            Band(6.9f,.12f,.036f,0x9694C0);
            Medallion(12,3.45f,0xA6B5C9,0x384B68);
            for(int i=0;i<18;i++)
            {
                var p=Rad(i*20,13.5f,.032f);
                for(int k=0;k<5;k++)
                {
                    var q=Rad(i*20+R(-6,6),12-k*1.19f,.032f);
                    m.Triangle(p,p+Rad(90+i*20,.14f),q,0x29334A);
                    p=q;
                }
                if(i%3==0) Banner(Rad(i*20+9,14.7f),6.2f,0x553284,0xEAD994);
            }
            for(int i=0;i<40;i++)
            {
                var p=Rad(i*9,R(20,36),-13);
                m.Crown(p,R(2.1f,5.5f),R(12,26),i%2==0?0x42476A:0x303B58,.42f);
            }
            for(int i=0;i<24;i++)
            {
                var p=Rad(i*15,14.55f);
                m.Crown(p,1.2f,R(.36f,1.3f),0x323A56,.6f);
                if(i%4==0) Post(p,2,.52f,Ink,0x9DD9F5);
            }
            // Torn silhouettes of distant forks behind the stone spires.
            for(int i=0;i<4;i++)
            {
                var p=Rad(i*90+16,35,24);
                for(int k=0;k<7;k++)
                {
                    var branch=Rad(i*90+106,.18f);
                    var q=p+Rad(i*90+106,k%2==0?-2.35f:1.26f,k%2==0?-3.7f:-.42f);
                    m.Quad(p,p+branch,q+branch,q,0xEEF5FF);
                    if(k==2) m.Triangle(q,q+branch,q+Rad(i*90+106,3,-4),0xC8DBFF);
                    p=q;
                }
            }
            Weather(0xBDD7EE,520,10,13,3.1f,.024f,11);
        }

        void Banner(Vector3 p,float h,int cloth,int sigil)
        {
            Post(p,h,.17f,Cedar,Gold);
            m.Box(p.x+.49f,h-.24f,p.z,1.63f,.12f,.16f,Cedar);
            m.Box(p.x+.63f,h-3.25f,p.z,1.13f,3,.065f,cloth);
            m.Box(p.x+.63f,h-3.06f,p.z,1.14f,.1f,.09f,sigil);
            var center=p+new Vector3(.63f,h-1.44f,-.041f);
            m.Quad(center+Up(.62f),center+Vector3.right*.43f,center-Up(.62f),center-Vector3.right*.43f,sigil);
        }

        void Monastery()
        {
            Sky(0xE3F2FF,0x6098CA,0xFFFFEA,new Vector4(.41f,.25f,1,.072f),
                0xB4C6DE,0xFFEDD4,1.26f,-32);
            Peaks(0x667B99,0xF4FAFF,29);
            Ground(0xCCDCE7);
            Floor(0xCADCE4,0x758EA4,0xEDF8FE);
            for(int i=-6;i<=6;i++)
                m.Box(0,.015f,i*1.94f,6.2f,.01f,1.88f,i%3==0?0x90ADBF:0xA4BECC);
            Scatter(310,0xF8FFFF,0xB1C9DB,.52f,.15f,4);
            Pagoda(-13,24,4,0xB54128,0xEFF8FF);
            Pagoda(12,-28,3,0x963932,0xD4E7F5);
            for(int i=0;i<64;i++)
            {
                float a=i*137.5f;
                var p=Rad(a,R(16,38));
                if(Mathf.Abs(p.x)<10 && p.z>0) continue;
                float h=R(3.4f,11);
                Shade(p,h*.27f,0xACBDD3);
                m.Box(p.x,0,p.z,.36f,h*.59f,.36f,Cedar);
                for(int k=0;k<3;k++)
                {
                    float radius=h*(.24f-.041f*k);
                    var b=p+Up(h*(.16f+.23f*k));
                    m.Crown(b,radius,.41f*h,0x264D54,.04f);
                    m.Crown(b+Up(h*.056f),radius*.94f,.38f*h,0xE9F6FF,.05f);
                }
            }
            for(int i=0;i<32;i++)
            {
                var p=Rad(i*11.25f,14.86f);
                if(i%4==1) Lantern(p,0xFFAA45);
                else m.Crown(p,1.29f,R(.34f,.98f),0xF4FEFF,.59f);
            }
            Weather(0xFEFFFF,70,9,1.48f,.66f,.083f);
        }

        void Canyon()
        {
            Sky(0xFFD28B,0xCE6236,0xFFFBC8,new Vector4(-.29f,.18f,1,.117f),
                0xD5AC97,0xFFDA92,1.58f,-68);
            Peaks(0xAE533B,0,17);
            Ground(0xDA9051);
            Floor(0xD99E5A,0x963D25,0xF7C272);
            Scatter(430,0xECBB6D,0xC18443,.41f,.054f);
            for(int i=0;i<23;i++)
            {
                var p=Rad(i*360f/23,R(21,39));
                float h=R(4.4f,18),r=R(3,7);
                m.Crown(p,r,h*.63f,0x97402E,.77f);
                m.Crown(p+Up(h*.57f),r*.8f,h*.19f,0xE28A4B,.82f);
                m.Crown(p+Up(h*.72f),r*.73f,h*.26f,0xB65131,.91f);
                m.Crown(p+Up(h*.95f),r*.71f,h*.05f,0xF1AD5B,.93f);
            }
            for(int i=0;i<30;i++)
            {
                var p=Rad(i*12,15);
                m.Crown(p,1.6f,R(.6f,1.4f),i%3==0?0xB4522C:0xB9613D,.53f);
                if(i%5==2) Banner(p,5,0x9A1D1F,0xFFCC63);
            }
            for(int side=-1;side<=1;side+=2)
            {
                float z=side*19;
                for(int j=-1;j<=1;j+=2)
                {
                    float x=j*7;
                    m.Box(x,0,z,4,6,4,0x9D442A);
                    for(int k=0;k<4;k++)
                        m.Box(x-1.68f+k*1.12f,6,z,.6f,.92f,4,0xBE592A);
                    m.Box(x,4.98f,z,4.35f,.48f,4.4f,0xE69343);
                    Banner(new Vector3(x,0,z),10,0x981D29,Gold);
                }
                m.Box(0,0,z,10,4.3f,1.8f,Cedar);
                m.Box(0,4.3f,z,11,.57f,2.2f,0xDA843F);
                for(int j=-4;j<=4;j++) m.Box(j,0,z,.11f,4.26f,1.94f,Ink);
            }
            Weather(0xFFDD8B,30,4,1,5,.052f,2.6f);
        }
    }
}
#endif
