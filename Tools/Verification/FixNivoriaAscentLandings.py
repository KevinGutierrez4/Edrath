from pathlib import Path
p=Path('C:/Users/Kevin/EDRARH/Assets/Game/Scripts/Phase10/Runtime/NivoriaPermafrostAscent.cs');s=p.read_text(encoding='utf-8');assert 'const float landingReach' not in s
old='''                EWalkSurface(i==0?"AscentEntryBridge":"MountainSwitchbackRamp",a,b,6,Wood);
                int boards=Mathf.CeilToInt(Vector3.Distance(a,b)/.65f);for(int j=0;j<boards;j++){var p=Vector3.Lerp(a,b,(j+.5f)/boards);var plank=Box("AscentWeatheredDeckPlank",p+Vector3.up*.025f,new Vector3(6,.05f,.58f),j%6==0?Snow:Wood,false);plank.transform.localRotation=Quaternion.LookRotation(dir);}
                var railDir=(b-a).normalized;var ra=a+railDir*(i==0?0:5);var rb=b-railDir*5;'''
new='''                const float landingReach=7.2f;float distance=Vector3.ProjectOnPlane(b-a,Vector3.up).magnitude,startFlat=i==0?0:landingReach,endFlat=landingReach;
                Vector3 FloorAt(float u){var p=Vector3.Lerp(a,b,u);p.y=Mathf.Lerp(a.y,b.y,Mathf.Clamp01((u*distance-startFlat)/(distance-startFlat-endFlat)));return p;}
                var ra=a+dir*startFlat;var rb=b-dir*endFlat;ra.y=a.y;rb.y=b.y;
                if(startFlat>0)EWalkSurface("AscentLevelLandingDeparture",a,ra,6,Wood);EWalkSurface(i==0?"AscentEntryBridge":"MountainSwitchbackRamp",ra,rb,6,Wood);EWalkSurface("AscentLevelLandingArrival",rb,b,6,Wood);
                int boards=Mathf.CeilToInt(Vector3.Distance(a,b)/.65f);for(int j=0;j<boards;j++){float u=(j+.5f)/boards;var p=FloorAt(u);var tangent=FloorAt(Mathf.Min(1,u+.005f))-p;var plank=Box("AscentWeatheredDeckPlank",p+Vector3.up*.025f,new Vector3(6,.05f,.58f),j%6==0?Snow:Wood,false);plank.transform.localRotation=Quaternion.LookRotation(tangent.sqrMagnitude>.00001f?tangent:dir);}'''
assert old in s,'Source differed from staged landing fix';s=s.replace(old,new,1);p.write_text(s,encoding='utf-8');print('Flattened ramp arrivals/departures before square landing boundaries; same physical path and tests')
