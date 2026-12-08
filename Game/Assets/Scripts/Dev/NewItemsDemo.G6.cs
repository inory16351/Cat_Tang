using System.Collections;
using UnityEngine;

namespace CatTang.Dev
{
    public partial class NewItemsDemo
    {
        static IEnumerator RunG6(NewItemsDemo host, string folder)
        {
            yield return Scene(host, folder, "icelock", 90, () => { Load(1003, 2); Guns(2001, 2001); Foe(Cl(P.transform.position)); }, c => LockReview());
            yield return Scene(host, folder, "icebloom", 100, () => { Load(1003, 6); Guns(2001, 2001); Foe(Cl(P.transform.position)); }, c => LockReview());
        }
        static IEnumerator LockReview()
        {
            yield return Wait(0.2f);
            if (foes.Count == 0 || !foes[0]) yield break;
            var enemy = foes[0];
            enemy.health.ApplyTimeLock(1.1f);
            enemy.WatchTimeLock(P);
            OblivionFx.Lock(enemy.transform);
        }
    }
}
