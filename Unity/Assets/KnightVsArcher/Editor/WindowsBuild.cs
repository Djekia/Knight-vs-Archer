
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

        [MenuItem("Knight vs Archer/Prepare main scene")]
        public static void Prepare()
        {
            Directory.CreateDirectory(root+"/Scenes");
            Directory.CreateDirectory(root+"/Resources");
            ResourceMaterial("DuelStandard","Standard");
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
            PlayerSettings.bundleVersion="1.6.1";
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
            const string folder="Builds/Windows-1.6.1";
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
