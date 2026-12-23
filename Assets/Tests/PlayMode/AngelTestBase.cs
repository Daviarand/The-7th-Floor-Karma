using System.Collections;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Pemain dan Angel di lantai uji, tanpa MainScene.</summary>
public abstract class AngelTestBase : FloorTestBase
{
    protected AngelAI angel;

    protected IEnumerator Siapkan()
    {
        yield return SiapkanPemain();
        interactor.GetComponent<CharacterController>().enabled = false;
        var go = new GameObject("Angel Uji");
        go.AddComponent<NavMeshAgent>().enabled = false;
        angel = go.AddComponent<AngelAI>();
        yield return null;
        yield return null;
    }

    protected void Letakkan(Vector3 posisiAngel, Vector3 arahAngel, Vector3 posisiPemain, Vector3 arahPemain)
    {
        angel.Relocate(posisiAngel);
        angel.transform.rotation = Quaternion.LookRotation(arahAngel);
        interactor.transform.position = posisiPemain + Vector3.up * 0.98f;
        interactor.transform.rotation = Quaternion.LookRotation(arahPemain);
        interactor.view.localRotation = Quaternion.identity;
        Physics.SyncTransforms();
    }

    /// <summary>Mencari deretan sel terbuka lurus, misalnya lorong.</summary>
    protected (Vector3 awal, Vector3 arah) Lurus(int sel)
    {
        var l = Builder.Layout;
        for (int x = 0; x < FloorLayout.Size; x++)
            for (int y = 0; y < FloorLayout.Size; y++)
                foreach (var d in FloorLayout.Directions)
                {
                    var c = new Vector2Int(x, y);
                    bool cocok = l.RoomAt(c) == null;
                    for (int i = 0; i < sel - 1 && cocok; i++, c += d)
                        cocok = FloorLayout.InBounds(c + d) && l.RoomAt(c + d) == null && l.GetEdge(c, d) == EdgeType.Open;
                    if (cocok) return (l.CellCenter(new Vector2Int(x, y)), new Vector3(d.x, 0, d.y));
                }
        Assert.Fail("tidak ada lorong lurus");
        return default;
    }

    protected (Vector3 tengah, Vector3 arah) Sisi(EdgeType jenis)
    {
        var l = Builder.Layout;
        for (int x = 0; x < FloorLayout.Size; x++)
            for (int y = 0; y < FloorLayout.Size; y++)
                foreach (var d in new[] { Vector2Int.right, Vector2Int.up })
                {
                    var c = new Vector2Int(x, y);
                    if (FloorLayout.InBounds(c + d) && l.GetEdge(c, d) == jenis && (l.RoomAt(c) == null || l.RoomAt(c + d) == null))
                        return ((l.CellCenter(c) + l.CellCenter(c + d)) / 2, new Vector3(d.x, 0, d.y));
                }
        Assert.Fail("sisi tidak ditemukan");
        return default;
    }
}
