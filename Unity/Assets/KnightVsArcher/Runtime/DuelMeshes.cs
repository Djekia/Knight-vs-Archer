
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KnightVsArcher
{
    public static class DuelMeshes
    {
        private static readonly Dictionary<PrimitiveType,Mesh> Simple=new();
        private static Material template;
        public static bool IsSharedPrimitive(Mesh mesh)=>Simple.ContainsValue(mesh);
        public static Material Material(string name,Color color,float metal=0,float gloss=.23f)
        {
            if(!template) template=Resources.Load<Material>("DuelStandard");
            var material=template?new Material(template):new Material(Shader.Find("Standard"));
            material.name=name;
            material.color=color;material.SetFloat("_Metallic",metal);material.SetFloat("_Glossiness",gloss);
            return material;
        }
        public static Color Hex(uint rgb)=>new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f);
        public static Transform Group(string name,Transform root,Vector3 position=default)
        {
            var node=new GameObject(name).transform;
            if(root)node.SetParent(root,false);
            node.localPosition=position;
            return node;
        }
        public static Transform Shape(string name,Transform parent,PrimitiveType primitive,Material material,Vector3 pos,Vector3 scale)
        {
            if(!Simple.TryGetValue(primitive,out Mesh mesh)) {
                var sample=GameObject.CreatePrimitive(primitive);sample.SetActive(false);
                mesh=sample.GetComponent<MeshFilter>().sharedMesh;
                Simple.Add(primitive,mesh);
                if(Application.isPlaying)Object.Destroy(sample);else Object.DestroyImmediate(sample);
            }
            Transform t=Skin(name,parent,mesh,material);
            t.localPosition=pos;t.localScale=scale;return t;
        }
        public static Transform Skin(string name,Transform parent,Mesh mesh,Material material)
        {
            var t=Group(name,parent);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            return t;
        }
        public static Mesh Lathe(string name,(float radius,float y)[] profile,float depth,int sectors=16)
        {
            var p=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            for(int ring=0;ring<profile.Length;ring++) {
                var (radius,y)=profile[ring];
                for(int i=0;i<=sectors;i++) {
                    float theta=i*Mathf.PI*2/sectors;
                    p.Add(new Vector3(Mathf.Sin(theta)*radius,y,Mathf.Cos(theta)*radius*depth));
                    uv.Add(new Vector2((float)i/sectors,(float)ring/(profile.Length-1)));
                    if(ring+1>=profile.Length||i==sectors)continue;
                    int a=ring*(sectors+1)+i,b=a+sectors+1;
                    tris.Add(a);tris.Add(a+1);tris.Add(b);
                    tris.Add(b);tris.Add(a+1);tris.Add(b+1);
                }
            }
            return Mesh(name,p,uv,tris);
        }

        public static Mesh Plate(string name,Vector2[] outline,float depth)
        {
            var p=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            Vector2 center=Vector2.zero;
            foreach(var v in outline)center+=v/outline.Length;
            for(int face=0;face<2;face++){
                p.Add(new Vector3(center.x,center.y,face*depth));uv.Add(center);
                foreach(var v in outline){p.Add(new Vector3(v.x,v.y,face*depth));uv.Add(v);}
            }
            int half=outline.Length+1;
            for(int j=1;j<half;j++){
                int k=j==half-1?1:j+1;
                tris.Add(0);tris.Add(j);tris.Add(k);
                tris.Add(half);tris.Add(half+k);tris.Add(half+j);
                tris.Add(j);tris.Add(half+j);tris.Add(k);
                tris.Add(k);tris.Add(half+j);tris.Add(half+k);
            }
            return Mesh(name,p,uv,tris);
        }
        public static Mesh Mesh(string name,List<Vector3> p,List<Vector2> uv,List<int> tris)
        {
            var mesh=new Mesh{name=name};
            if(p.Count>65000)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(p);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
        public static void Segment(Transform node,Vector3 a,Vector3 b)
        {
            Vector3 ray=b-a;
            if(ray.sqrMagnitude<.00001f)return;
            node.SetLocalPositionAndRotation(a,Quaternion.FromToRotation(Vector3.up,ray.normalized));
            Vector3 scale=node.localScale; scale.y=ray.magnitude;
            node.localScale=scale;
        }
        public static Vector2[] Scaled(Vector2[] input,float factor)
        {
            var output=new Vector2[input.Length];for(int i=0;i<input.Length;i++)output[i]=input[i]*factor;
            return output;
        }
    }
}
