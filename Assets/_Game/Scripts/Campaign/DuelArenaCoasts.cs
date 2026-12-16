#if UNITY_EDITOR
using UnityEngine;

namespace SekiroLike.Campaign
{
    internal sealed partial class DuelArenaBaker
    {
        void Sea(int water,int light,int deep)
        {
            for(int i=0;i<16;i++) Band(13+i*4,4,-.44f,water);
            for(int i=0;i<660;i++)
            {
                var p=Rad(R(0,360),R(14.4f,55),-.4f);
                float width=R(.28f,2.6f);
                m.Quad(p-Vector3.right*width,p+Vector3.forward*.13f+Up(.05f),
                    p+Vector3.right*width,p-Vector3.forward*.1f,i%3==0?light:deep);
            }
        }

        void Harbour()
        {
            Sky(0xFFDEC0,0x4DABD0,0xFFFFD9,new Vector4(-.55f,.19f,1,.073f),
                0xBAD5D9,0xFFECB7,1.4f,38);
            Peaks(0x386E81,0,9);
            Sea(0x268790,0xB6F4DD,0x317588);
            Floor(0x53352B,0x6B4435,0xD49351);
            for(int i=-23;i<=23;i++)
            {
                float z=i*.6f;
                float w=Mathf.Sqrt(14.3f*14.3f-z*z);
                float seam=R(-.52f,.52f)*w;
                m.Box((seam-w)/2,.016f,z,w+seam-.026f,.014f,.577f,i%3==0?0xAC754C:0xB68258);
                m.Box((seam+w)/2,.016f,z,w-seam-.026f,.014f,.577f,i%3==2?0xBA865B:0x9E6948);
                for(int j=-1;j<=1;j+=2)
                    m.Box(seam+j*.12f,.032f,z,.058f,.009f,.061f,Ink);
            }
            for(int i=0;i<24;i++)
            {
                var p=Rad(i*15,14.52f);
                Post(p,1.35f,.42f,Cedar,0xE2BC7B);
                var next=Rad(i*15+15,14.52f);
                for(int j=0;j<8;j++)
                {
                    Vector3 Cable(float t)=>Vector3.Lerp(p,next,t)+Up(1.2f-1.45f*t*(1-t));
                    var a=Cable(j/8f);
                    var b=Cable((j+1)/8f);
                    m.Quad(a,b,b+Up(.075f),a+Up(.075f),0xE4C797);
                }
            }
            for(int i=0;i<7;i++)
            {
                var p=Rad(i*51-18,R(23,36));
                float h=R(6,12);
                m.Box(p.x,-.46f,p.z,8.8f,1.32f,2.42f,Cedar);
                m.Box(p.x,.55f,p.z,9.4f,.28f,2.58f,Gold);
                for(int side=-1;side<=1;side+=2)
                {
                    var rail=p+Vector3.right*(side*4.35f);
                    var prow=rail+new Vector3(side*1.82f,1.36f,0);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var face=rail+Vector3.forward*(sign*1.21f);
                        m.Triangle(face-Up(.46f),face+Up(.84f),prow,Cedar);
                        m.Triangle(face+Up(.84f),face+Up(.68f),prow,Gold);
                    }
                    var rope=rail+Up(.82f);
                    m.Triangle(rope,rope+Vector3.right*.065f,p+Up(h),Cedar);
                }
                Post(p,h,.22f,Cedar,Ink);
                for(int j=0;j<6;j++)
                {
                    float y=1.22f+j*(h-1.8f)/6;
                    float w=5.2f-.36f*j;
                    var a=p+new Vector3(-w*.48f,y,-.19f);
                    var b=a+Vector3.right*w;
                    var lift=Up((h-1.8f)/6);
                    m.Quad(a,b,b+lift-Vector3.right*.25f,a+lift,i%2==0?0xBD4429:Ivory);
                    m.Box(p.x,y,p.z,w+.32f,.085f,.54f,0x71332C);
                }
                m.Triangle(p+Up(h),p+Up(h-.83f),p+new Vector3(2.8f,h-.58f,0),0xD32826);
            }
            for(int i=0;i<15;i++)
            {
                var p=Rad(i*24,41,-1);
                m.Crown(p,R(2,6),R(1,5),0x316069,.46f);
            }
        }

        void MoonTide()
        {
            Sky(0x8D92CB,0x171639,0xFBFED5,new Vector4(.54f,.185f,1,.105f),
                0x999ECF,0xA7E5FF,1.5f,39);
            Peaks(0x241C50,0,11);
            Sea(0x244170,0x83AEDB,0x2F588C);
            Floor(0x38476A,0x202441,0x7AC6CC);
            for(int i=0;i<24;i++)
            {
                float a=i*15;
                m.Triangle(Rad(a,4,.021f),Rad(a+.23f,13.56f,.021f),Rad(a,13.56f,.021f),0x6683A4);
                var p=Rad(a,14.35f);
                if(i%3==0) Lantern(p,0x67FAEB);
                else m.Crown(p,.98f,.57f,0x313555,.5f);
            }
            Band(8,.08f,.026f,0x78BDC9);
            Band(8.34f,.038f,.026f,0xD3B56C);
            Medallion(8,4,0x71AFB6,0x415782);
            for(int i=0;i<10;i++)
            {
                var p=Rad(i*36+22,R(19,32));
                float h=R(3,8);
                for(int j=-1;j<=1;j+=2)
                    Post(p+Vector3.right*(j*2.6f),h,.52f,0x512453,0xE69A76);
                m.Box(p.x,h-.25f,p.z,7.8f,.53f,.82f,0xA64251);
                m.Box(p.x,h+.27f,p.z,8.6f,.31f,1.07f,Ink);
                m.Box(p.x,h-1.46f,p.z,6.85f,.24f,.57f,0xB44E50);
                m.Box(p.x,h-1.22f,p.z,.57f,.97f,.6f,Gold);
            }
            Pagoda(-13,29,3,0x51295C,0x19244F);
            for(int i=0;i<98;i++)
            {
                var p=Rad(i*137.5f,R(16,37));
                m.Box(p.x,-.43f,p.z,.5f,.72f,.5f,0x351E42);
                m.Box(p.x,.29f,p.z,.43f,.52f,.43f,0xFFAE58);
                m.Box(p.x,.81f,p.z,.55f,.09f,.55f,Cedar);
            }
            Weather(0x70FBEC,11,4.8f,.42f,.35f,.055f);
        }
    }
}
#endif
