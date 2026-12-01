using System;
using Gridforge.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Gridforge.UnityApp {
public sealed partial class Pitwall {
    RaceWorld editWorld;string editCameraTeam;int editCameraMode;
    CameraCalibration editOriginal,editCurrent;
    readonly Text[] editValues=new Text[11];
    static readonly string[] calibrationLabels={"Lateral (m)","Height (m)","Forward (m)","Pitch (°)","Yaw (°)","Roll (°)","Lens FOV (°)","Horizon lock","Pitch damping","Yaw damping","Road vibration"};
    static readonly float[] calibrationStep={.025f,.025f,.025f,1,1,1,1,.10f,.10f,.10f,.10f};
    void CancelCameraEdit(){
        if(editWorld!=null)editWorld.PreviewCamera(editCameraTeam,editCameraMode,editOriginal);
        editWorld=null;
    }
    void RefreshCameraCalibration(){
        if(editWorld==null)return;
        for(int i=0;i<editValues.Length;i++)if(editValues[i]){
            float v=editCurrent.Value(i);
            editValues[i].text=i<3?v.ToString("+0.000;-0.000;0.000"):i<7?v.ToString("+0;-0;0"):(v*100).ToString("0")+"%";
        }
        editWorld.PreviewCamera(editCameraTeam,editCameraMode,editCurrent);
    }
    void OpenCameraEditor(RaceWorld target){
        if(target==null||!target.Ready)return;
        if(!BroadcastHudLayout.IsOnboard(target.CameraMode)){target.SelectCamera(2);UpdateCameraText(target);}
        string team=target.FocusedTeam;int mode=target.CameraMode;
        if(string.IsNullOrEmpty(team))return;
        var panel=HudPopup("Onboard calibration",1010,66,562,764);panel.name="Onboard calibration";
        editWorld=target;editCameraTeam=team;editCameraMode=mode;
        editCurrent=editOriginal=target.GetCameraCalibration(team,mode);
        float X(float x)=>x*W/562f;float Y(float y)=>y*H/764f;
        Label(panel,"ONBOARD CALIBRATION",X(15),Y(8),X(532),Y(34),22,White);
        Label(panel,target.FocusedTeamName+"  /  "+compactCameraNames[mode]+"  ·  both drivers",X(15),Y(46),X(532),Y(25),15,Muted);
        for(int i=0;i<calibrationLabels.Length;i++){
            int index=i;float y=88+i*53;
            Label(panel,calibrationLabels[i],X(15),Y(y),X(244),Y(46),17,White);
            HudButton(panel,"−",X(260),Y(y),X(58),Y(46),()=>{editCurrent=editCurrent.Change(index,editCurrent.Value(index)-calibrationStep[index]);RefreshCameraCalibration();},false,22);
            editValues[i]=Label(panel,"",X(320),Y(y),X(150),Y(46),18,White,TextAnchor.MiddleCenter);
            HudButton(panel,"+",X(480),Y(y),X(66),Y(46),()=>{editCurrent=editCurrent.Change(index,editCurrent.Value(index)+calibrationStep[index]);RefreshCameraCalibration();},false,22);
        }
        HudButton(panel,"RESET",X(15),Y(686),X(160),Y(57),()=>{editCurrent=CameraCalibration.Default;RefreshCameraCalibration();},false,18);
        HudButton(panel,"CANCEL",X(185),Y(686),X(160),Y(57),CloseHudPopup,false,18);
        HudButton(panel,"SAVE",X(355),Y(686),X(192),Y(57),()=>{
            if(editWorld){editWorld.SaveCameraCalibration(editCameraTeam,editCameraMode);editWorld=null;}
            CloseHudPopup();
        },true,20);
        RefreshCameraCalibration();
    }
}
}
