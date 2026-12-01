using System;
using System.Collections.Generic;
using Gridforge.Core;
using UnityEngine;
namespace Gridforge.UnityApp {
/// <summary>Local, independent camera calibration cache. No reflection or external presets.</summary>
public sealed class CameraCalibrationStore {
    readonly Dictionary<(string,int),CameraCalibration> cache=new Dictionary<(string,int),CameraCalibration>();
    public CameraCalibration Get(string team,int mode){
        var cacheKey=(team,mode);if(cache.TryGetValue(cacheKey,out var c))return c;
        string key=CameraCalibration.Key(team,mode);
        c=CameraCalibration.Default;
        if(PlayerPrefs.HasKey(key)){
            try{c=JsonUtility.FromJson<CameraCalibration>(PlayerPrefs.GetString(key)).Bounded();}
            catch(ArgumentException){c=CameraCalibration.Default;}
        }
        cache[cacheKey]=c;return c;
    }
    public void Preview(string team,int mode,CameraCalibration c)=>cache[(team,mode)]=c.Bounded();
    public void Save(string team,int mode){
        string key=CameraCalibration.Key(team,mode);
        PlayerPrefs.SetString(key,JsonUtility.ToJson(Get(team,mode)));PlayerPrefs.Save();
    }
}
}
