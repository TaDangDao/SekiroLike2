Shader "Hidden/SekiroLike/ValleyAtlas"
{
    SubShader
    {
        Pass
        {
            ZTest Always Cull Off ZWrite Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float4 _Paths[32];
            int _PathCount;
            float4 _Center, _Step, _Grass, _LightGrass, _Gate;
            sampler2D _Cells;

            float hash(float2 p)
            {
                float3 v = frac(p.xyx * float3(.1031,.1030,.0973));
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }
            float noise(float2 p)
            {
                float2 a = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                            lerp(hash(a+float2(0,1)),hash(a+1),f.x), f.y);
            }
            float3 land(float2 p, float patch, float grain, float fleck, float fine,
                        float variation, float3 cellData, float edge, float2 d, float coast)
            {
                float paint = floor(saturate(grain*.86+.16*variation)*12)/12;
                float3 grass = lerp(_Grass.xyz,_LightGrass.xyz,saturate(1.8*paint-.33));
                grass += (fleck-.5)*.046;
                grass *= 1-.15*cellData.g;
                grass += step(.967,fleck)*float3(.09,.09,.01);
                float grid = 1-smoothstep(.02,.091,edge);
                grass *= 1-.102*grid;
                if (cellData.b>.5)
                {
                    // Golden terraces separated by narrow green embankments.
                    float2 q = abs(d);
                    float2 field = q*float2(.395,.48);
                    float stalk = frac((p.x+.06*fine)*3.1);
                    float3 rice = lerp(float3(.73,.49,.12),float3(1,.84,.29),patch*.47+fleck*.24+.29*step(.34,stalk));
                    if(max(field.x,field.y)<1 && min(q.x,q.y)>.11) grass = rice;
                }
                if(coast>-.4) grass = lerp(grass,float3(.95,.825,.55)+(.08*fleck),saturate(coast+.4));

                float2 court = abs(p-_Gate.xy);
                float2 blocks = float2(p.x*1.2+frac(floor(p.y*1.6)*.5),p.y*1.6);
                float2 joint = abs(frac(blocks)-.5);
                float3 stone = float3(.5,.46,.39)+.085*hash(floor(blocks))-.091*step(.45,max(joint.x,joint.y));
                grass = lerp(grass,stone,1-smoothstep(1,1.07,max(court.x/10.5,court.y/7.5)));
                float path = 200;
                float2 k = p + float2(patch-.5,noise(p*.45+7)-.5)*.48;
                for(int i=0;i<_PathCount;i++)
                {
                    float2 start=_Paths[i].xy;
                    float2 v=_Paths[i].zw-start;
                    path=min(path,length(k-start-v*saturate(dot(k-start,v)/dot(v,v))));
                }
                float cobble = hash(floor(float2(p.x*2+frac(floor(p.y*3)*.5),p.y*3)));
                float3 road = lerp(float3(.67,.485,.274),float3(.94,.805,.53),.45*patch+.2*cobble+.2*fleck);
                road -= .084*(1-smoothstep(.02,.12,abs(path-.39)));
                float apron = max(1-smoothstep(3.4,4.7,length(k)),1-smoothstep(2.4,3.6,length(k-float2(6,12))));
                grass = lerp(grass,road*.9,apron);
                grass *= 1-.16*(1-smoothstep(.86,1.14,path));
                grass = lerp(grass,road,1-smoothstep(.75,.94,path));

                float river = abs(p.x+15-2.5*sin(p.y*.18)-1.3*sin(p.y*.36));
                float bank = river-1.48-(patch-.5)*.36-.18*sin(p.y*.9);
                if(bank < .55)
                {
                    float ripples = noise(p*float2(2,10));
                    float3 water = lerp(float3(.07,.49,.59),float3(.28,.79,.76),saturate(.5*river+fine*.24));
                    water += .19*step(.82,ripples);
                    if(bank>0) water = bank<.13 ? float3(.8,.94,.79) : float3(.66,.61,.37)+patch*.15;
                    grass = lerp(water,grass,smoothstep(.32,.55,bank));
                }
                return grass;
            }
            float3 atlas(float2 uv)
            {
                float2 ground = (uv-.5)*float2(192,144);
                float2 p = ground + _Center.xy;
                float fleck = hash(floor(uv * float2(2048,1536)));
                float fine = noise(p*2.3);
                float patch = noise(p*.63);
                float hills = noise(p*.107);
                float grain = fine*.25 + patch*.32 + hills*.43;
                float2 cell = ground+_Step.zw;
                float row = round(cell.y/_Step.y);
                float col = round(cell.x/_Step.x-.5*abs(fmod(row,2)));
                float2 d = cell - float2((col+.5*abs(fmod(row,2)))*_Step.x,row*_Step.y);
                if (dot(abs(d),float2(.5,.8660254)) > _Step.x*.5)
                {
                    row += sign(d.y);
                    col = round(cell.x/_Step.x-.5*abs(fmod(row,2)));
                    d = cell-float2((col+.5*abs(fmod(row,2)))*_Step.x,row*_Step.y);
                }
                float2 id = float2(col,row);
                float edge = _Step.x*.5 - max(abs(d.x),dot(abs(d),float2(.5,.8660254)));
                float variation = hash(id);
                float3 cellData = tex2Dlod(_Cells,float4((id+0.5)/float2(19,17),0,0)).rgb;
                float2 qCoast = abs(ground)-float2(51,37);
                float island = length(max(qCoast,0))+min(0,max(qCoast.x,qCoast.y))-7;
                float coast = island + (noise(p*.16)-.5)*3.3 + .42*(patch-.5);
                float3 result = 0;
                if (coast>1.9)
                {
                    float wave = noise(p*float2(1.2,9));
                    float3 sea = lerp(float3(.22,.77,.77),float3(.067,.31,.48),saturate(coast*.08));
                    sea += (grain-.5)*.095 + .23*step(.86,wave);
                    if(coast<2.4 || abs(coast-3.6+wave)<.085) sea = float3(.82,.95,.84);
                    result = lerp(sea,float3(.067,.31,.48),smoothstep(18,26,coast));
                }
                else
                {
                    result = land(p,patch,grain,fleck,fine,variation,cellData,edge,d,coast);
                }
                return result;
            }
            float4 frag(v2f_img i) : SV_Target
            {
                float3 rgb=saturate(atlas(i.uv));
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=GammaToLinearSpace(rgb);
                #endif
                return float4(rgb,1);
            }
            ENDCG
        }
    }
}
