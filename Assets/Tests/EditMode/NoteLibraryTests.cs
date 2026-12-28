using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;

public class NoteLibraryTests
{
    [Test]
    public void SatuCatatanUntukTiapRuanganSelainLobi()
    {
        var ruangan = Enum.GetValues(typeof(RoomType)).Cast<RoomType>().Where(r => r != RoomType.Lobi);
        CollectionAssert.AreEquivalent(ruangan, NoteLibrary.Rooms);
        Assert.AreEqual(7, NoteLibrary.Rooms.Select(NoteLibrary.TextFor).Distinct().Count());
        Assert.IsTrue(NoteLibrary.Rooms.All(r => NoteLibrary.TextFor(r).Length > 10));
    }

    [Test]
    public void YangBelumDitemukanDidahulukan()
    {
        var ditemukan = new HashSet<RoomType>();
        for (int i = 0; i < 2; i++)
        {
            var muncul = NoteLibrary.Pick(4, ditemukan, new Random(i));
            Assert.AreEqual(4, muncul.Distinct().Count());
            if (i == 0) Assert.IsFalse(muncul.Any(ditemukan.Contains));
            else Assert.AreEqual(3, muncul.Count(r => !ditemukan.Contains(r)));
            ditemukan.UnionWith(muncul);
        }
        Assert.AreEqual(7, ditemukan.Count, "dua percobaan cukup untuk menemukan semuanya");
    }
}
