using UnityEditor;
using UnityEngine;

public sealed class TransferAudioImport : AssetPostprocessor
{
    public const string Folder="Assets/Lab/Resources/ControlAudio/";
    void OnPreprocessAudio()
    {
        if(!assetPath.StartsWith(Folder)) return;
        var importer=(AudioImporter)assetImporter;
        var settings=importer.defaultSampleSettings;
        bool music=assetPath.EndsWith("/InsideGlass.wav") || assetPath.EndsWith("/OpenCircuit.wav");
        bool bed=music || assetPath.EndsWith("/Ventilation.wav") || assetPath.EndsWith("/Facility.wav")
            || assetPath.EndsWith("/Circulation.wav");
        settings.loadType=music?AudioClipLoadType.Streaming:
            bed?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat=bed?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;
        settings.quality=.85f;
        settings.preloadAudioData=!music;
        settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
        importer.forceToMono=false;
        importer.defaultSampleSettings=settings;
    }
    public static int Refresh()
    {
        AssetDatabase.Refresh();
        var files=System.IO.Directory.GetFiles(Folder,"*.wav");
        foreach(string path in files) AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
        return files.Length;
    }
}
