using UnityEngine;

namespace KnightVsArcher
{
    // Procedural soft sprites shared by combat sparks, dust, ash and rain so
    // particles read as lit motes instead of hard squares.
    public static class DuelFx
    {
        private static Texture2D glow;
        private static Material material;
        public static Texture2D Glow
        {
            get{
                if(glow)return glow;
                const int n=64;
                glow=new Texture2D(n,n,TextureFormat.RGBA32,false,true){name="Particle glow",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                var pixels=new Color[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                    float u=(x+.5f)/n*2-1,v=(y+.5f)/n*2-1;
                    float r=Mathf.Sqrt(u*u+v*v);
                    float halo=Mathf.SmoothStep(0,1,Mathf.Clamp01(1-r));
                    float core=Mathf.Exp(-r*r*7f);
                    pixels[y*n+x]=new Color(1,1,1,Mathf.Clamp01(halo*halo*.72f+core*.42f));
                }
                glow.SetPixels(pixels);glow.Apply();
                return glow;
            }
        }
        public static Material Material
        {
            get{
                if(material)return material;
                var source=Resources.Load<Material>("DuelParticles");
                if(!source)return null;
                material=new Material(source){name="Duel particles (soft)"};
                material.mainTexture=Glow;
                return material;
            }
        }
    }
}
