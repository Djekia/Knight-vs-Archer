
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KnightVsArcher
{
    public static class WindowsBuild
    {
        const string root="Assets/KnightVsArcher";
        const string scenePath=root+"/Scenes/Duel.unity";
        // The one place a release version is typed. It names the build folder and
        // reaches the game through Player Settings.
        const string version="2.0.1";

        [MenuItem("Knight vs Archer/Prepare main scene")]
        public static void Prepare()
        {
            Directory.CreateDirectory(root+"/Scenes");
            Directory.CreateDirectory(root+"/Resources");
            ResourceMaterial("DuelStandard","Standard");
            PrepareLion();
            PrepareHuscarl();
            ResourceMaterial("DuelSky","Skybox/Procedural");
            ResourceMaterial("DuelParticles","Particles/Standard Unlit");
            if(!File.Exists(scenePath)){
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                new GameObject("Knight vs Archer").AddComponent<DuelGame>();
                EditorSceneManager.SaveScene(scene,scenePath);
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
            PlayerSettings.productName="Knight vs Archer";
            PlayerSettings.companyName="Knight vs Archer";
            var recruit=AssetDatabase.LoadAssetAtPath<GameObject>(root+"/Resources/Characters/Mercenary.fbx");
            var polearm=AssetDatabase.LoadAssetAtPath<GameObject>(root+"/Resources/Characters/Mercenary_Pollaxe.fbx");
            if(!recruit||!recruit.GetComponentInChildren<SkinnedMeshRenderer>()||!polearm||!polearm.GetComponentInChildren<MeshFilter>())
                throw new InvalidOperationException("The mercenary's skinned model and pollaxe FBXs must be imported before building.");
            var ranger=AssetDatabase.LoadAssetAtPath<GameObject>(root+"/Resources/Characters/Archer_Rigged.fbx");
            var rangerBow=AssetDatabase.LoadAssetAtPath<GameObject>(root+"/Resources/Characters/Archer_Equipment.fbx");
            if(!ranger||!ranger.GetComponentInChildren<SkinnedMeshRenderer>()||!rangerBow||!rangerBow.GetComponentInChildren<MeshFilter>())
                throw new InvalidOperationException("The generated archer's skinned model and bow FBXs must be imported before building.");
            foreach(string name in new[]{"MedievalDream","MedievalStory"}){
                string path=root+"/Resources/CombatAudio/"+name+".ogg";
                if(!(AssetImporter.GetAtPath(path) is AudioImporter music))throw new InvalidOperationException("Missing music "+name);
                var sample=music.defaultSampleSettings;
                if(sample.loadType!=AudioClipLoadType.Streaming||music.forceToMono){
                    sample.loadType=AudioClipLoadType.Streaming;
                    sample.compressionFormat=AudioCompressionFormat.Vorbis;sample.quality=.86f;
                    music.defaultSampleSettings=sample;music.forceToMono=false;music.SaveAndReimport();
                }
            }
            PrepareImpact("SwordMetal.mp3");
            PrepareImpact("PollaxeHit.wav");
            PlayerSettings.bundleVersion=version;
            PlayerSettings.defaultScreenWidth=1280;
            PlayerSettings.defaultScreenHeight=800;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.runInBackground=true;
            PlayerSettings.colorSpace=ColorSpace.Linear;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Knight vs Archer/Build Windows")]
        public static void Build()
        {
            Prepare();
            string folder="Builds/Windows-"+version;
            Directory.CreateDirectory(folder);
            BuildReport report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{scenePath},target=BuildTarget.StandaloneWindows64,
                locationPathName=folder+"/Knight vs Archer.exe",options=BuildOptions.None,
            });
            if(report.summary.result!=BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows build {report.summary.result}. Errors {report.summary.totalErrors}.");
            File.Copy("Music Credits.txt",folder+"/Music Credits.txt",true);
            Debug.Log($"KVA Windows build passed. Files {report.summary.totalSize} bytes, elapsed {report.summary.totalTime}.");
        }

        private static void PrepareHuscarl()
        {
            const string folder=root+"/Resources/Characters/Huscarl/";
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(root+"/Resources/Characters/Huscarl_Company.fbx");
            foreach(var src in model.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials){
                string key=src.name;
                string path=folder+key+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){
                    mat=new Material(Shader.Find("Standard"));
                    AssetDatabase.CreateAsset(mat,path);
                }
                string texture=folder+(key=="steel_dark"?"steel_polished":key);
                mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texture+"_albedo.png");
                mat.color=key switch {
                    "steel_dark"=>new Color(.48f,.47f,.45f),
                    "skin"=>new Color(.78f,.55f,.39f),
                    "hair_beard"=>new Color(.24f,.15f,.09f),
                    "trousers_dark"=>new Color(.23f,.22f,.19f),
                    "leg_wraps"=>new Color(.50f,.45f,.34f),
                    _=>mat.mainTexture?Color.white:src.color};
                bool metallic=key.StartsWith("brass")||key.StartsWith("steel")||key=="helmet_perf";
                mat.SetFloat("_Metallic",metallic?.74f:0);
                mat.SetFloat("_Glossiness",metallic?.59f:key.StartsWith("leather")?.32f:.19f);
                var normal=texture+"_normal.png";
                if(AssetImporter.GetAtPath(normal) is TextureImporter importer){
                    if(importer.textureType!=TextureImporterType.NormalMap){
                        importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();
                    }
                    mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
                    mat.SetFloat("_BumpScale",.65f);mat.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(mat);
            }
        }

        private static void PrepareLion()
        {
            const string folder=root+"/Resources/Characters/";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"Lion_Company.fbx");
            if(!prefab||!prefab.GetComponentInChildren<SkinnedMeshRenderer>())throw new InvalidOperationException("Missing Lion Knight rig");
            Texture2D Map(string name,bool normal=false,bool color=false){
                string path=folder+name+".png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                if(importer.textureType!=type||importer.sRGBTexture!=color){
                    importer.textureType=type;importer.sRGBTexture=color;importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            var m=AssetDatabase.LoadAssetAtPath<Material>(folder+"LionPlate.mat");
            if(!m){
                m=new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m,folder+"LionPlate.mat");
            }
            m.mainTexture=Map("LionCloth",color:true);
            m.SetTexture("_BumpMap",Map("LionRelief",normal:true));
            m.SetTexture("_MetallicGlossMap",Map("LionSteel"));
            m.SetFloat("_GlossMapScale",.83f);m.SetFloat("_BumpScale",.7f);
            m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_METALLICGLOSSMAP");
            EditorUtility.SetDirty(m);AssetDatabase.SaveAssets();
        }

        private static void PrepareImpact(string file)
        {
            string path=root+"/Resources/CombatAudio/"+file;
            if(!(AssetImporter.GetAtPath(path) is AudioImporter importer))
                throw new InvalidOperationException("Missing combat recording "+path);
            var settings=importer.defaultSampleSettings;
            if(importer.forceToMono&&settings.compressionFormat==AudioCompressionFormat.PCM&&
               settings.loadType==AudioClipLoadType.DecompressOnLoad&&settings.preloadAudioData)return;
            importer.forceToMono=true;
            settings.compressionFormat=AudioCompressionFormat.PCM;
            settings.loadType=AudioClipLoadType.DecompressOnLoad;
            settings.preloadAudioData=true;
            importer.defaultSampleSettings=settings;
            importer.SaveAndReimport();
        }

        private static void ResourceMaterial(string file,string shaderName)
        {
            var path=root+"/Resources/"+file+".mat";
            if(AssetDatabase.LoadAssetAtPath<Material>(path))return;
            var shader=Shader.Find(shaderName);
            if(!shader)throw new InvalidOperationException("Missing Unity shader "+shaderName);
            var material=new Material(shader){name=file};
            if(file=="DuelParticles"){
                material.SetFloat("_Mode",2);
                material.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite",0);material.EnableKeyword("_ALPHABLEND_ON");
                material.renderQueue=3000;
            }
            AssetDatabase.CreateAsset(material,path);
        }
    }
}
