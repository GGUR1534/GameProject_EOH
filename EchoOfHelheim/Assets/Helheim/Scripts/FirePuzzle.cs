using UnityEngine;
using TMPro;

namespace Helheim
{
    public sealed class FirePuzzle : MonoBehaviour
    {
        public GameObject Vines;
        public Transform[] Braziers;
        public GameObject[] Flames;
        public TextMeshPro Status;
        public bool Burned { get; private set; }
        public bool Solved => Burned && lit[0] && lit[1];
        public int LitCount => (lit[0] ? 1 : 0) + (lit[1] ? 1 : 0);
        readonly bool[] lit = new bool[2];
        void Start() { foreach (var flame in Flames) flame.SetActive(false); Refresh(false); }
        public void ReceiveFire(Vector3 position, float radius)
        {
            bool changed = false;
            var barrier = Vines.GetComponent<Collider>();
            Vector3 nearest = barrier ? barrier.ClosestPoint(position) : Vines.transform.position;
            if (!Burned && Vector3.Distance(position, nearest) <= radius)
            { Burned = true; Vines.SetActive(false); changed = true; }
            for (int i = 0; i < 2; i++)
                if (!lit[i] && Vector3.Distance(position, Braziers[i].position) <= radius)
                { lit[i] = true; Flames[i].SetActive(true); changed = true; }
            if (changed) Refresh();
        }
        void Refresh(bool announce = true)
        {
            Status.text = Solved ? "EMBER SHARD UNSEALED" : $"FIRE / BRAZIERS {(lit[0] ? 1 : 0) + (lit[1] ? 1 : 0)} / 2";
            if (announce) HelheimGame.Instance.Say(Solved ? "The ember seal breaks. Recover the shard at the center." : "Fire burns vines and lights braziers. Light both to unseal the shard.");
        }
    }
}
