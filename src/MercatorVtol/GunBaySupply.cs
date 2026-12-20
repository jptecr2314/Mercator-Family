using System;
using System.Reflection;
using UnityEngine;

namespace JP.MercatorVtol
{
    // The native service RPC already updates the mass, total and price. On a
    // multi-magazine gun 0.35.1 also counts the loaded rounds in the reserve.
    // A partial delivery to an empty single-magazine gun can refill the
    // chamber to capacity despite the smaller total. Repack only the AC-75's own turrets when that RPC has finished.
    internal sealed class GunBaySupply : MonoBehaviour
    {
        Aircraft air;
        static readonly FieldInfo capacity=Field("magazineCapacity"), loaded=Field("bulletsLoaded"), reserve=Field("magazines");
        static FieldInfo Field(string name)=>typeof(Gun).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)
            ??throw new MissingFieldException(typeof(Gun).Name,name);

        void OnEnable()
        {
            air=GetComponent<Aircraft>();
            air.OnRearmUnit+=Service;
        }
        void OnDisable()
        {
            if(air)air.OnRearmUnit-=Service;
        }
        void Service()
        {
            foreach(var station in air.weaponStations)
            {
                if(!station.HasTurret() || station.Weapons.Count!=1 || !(station.Weapons[0] is Gun gun))continue;
                Repack(gun,station);
            }
        }

        internal static void Repack(Gun gun,WeaponStation station)
        {
            int size=(int)capacity.GetValue(gun);
            int total=gun.GetAmmoTotal();
            if(size<=0 || total<=0)return;
            int full=(total-1)/size;
            int current=total-size*full;
            bool pending=gun.GetReloadProgress()>0f;
            reserve.SetValue(gun,full);
            loaded.SetValue(gun,pending?0:current);
            if(!pending)return;
            // Keep the native timer. When the delivery ends partway through
            // a magazine, the loader will otherwise create a full one.
            station.Reloading=true;
            if(current==size)return;
            void Complete()
            {
                if(gun.GetReloadProgress()>0f)return;
                station.OnUpdated-=Complete;
                int remaining=gun.GetAmmoTotal();
                if(remaining>0)loaded.SetValue(gun,1+(remaining-1)%size);
            }
            station.OnUpdated+=Complete;
        }
    }
}
