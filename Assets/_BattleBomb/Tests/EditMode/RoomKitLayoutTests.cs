using System;
using BattleBomb.Editor.Art;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    public sealed class RoomKitLayoutTests
    {
        private const string Json =
            "{\"_kit\":\"TestRoom\",\"_artFolder\":\"Assets/Art/test\",\"_materialFolder\":\"Assets/M/test\"," +
            "\"_prefabPath\":\"Assets/P/TestRoom.prefab\",\"_unlit\":true," +
            "\"_floor\":{\"_file\":\"floor.png\",\"_width\":10,\"_depth\":6,\"_z\":0,\"_tile\":2.5}," +
            "\"_cards\":[{\"_piece\":\"wall\",\"_file\":\"wall.png\",\"_x\":1.5,\"_bottom\":0.25,\"_z\":3.6,\"_width\":12}]}";

        [Test]
        public void Parse_reads_the_kit_its_cards_and_its_floor()
        {
            RoomKitLayout layout = RoomKitLayout.Parse(Json);

            Assert.That(layout.Kit, Is.EqualTo("TestRoom"));
            Assert.That(layout.ArtFolder, Is.EqualTo("Assets/Art/test"));
            Assert.That(layout.MaterialFolder, Is.EqualTo("Assets/M/test"));
            Assert.That(layout.PrefabPath, Is.EqualTo("Assets/P/TestRoom.prefab"));
            Assert.That(layout.Unlit, Is.True);
            Assert.That(layout.Cards.Length, Is.EqualTo(1));
            Assert.That(layout.Cards[0].Piece, Is.EqualTo("wall"));
            Assert.That(layout.Cards[0].File, Is.EqualTo("wall.png"));
            Assert.That(layout.Cards[0].Z, Is.EqualTo(3.6f));
            Assert.That(layout.Floor.File, Is.EqualTo("floor.png"));
            Assert.That(layout.Floor.Depth, Is.EqualTo(6f));
        }

        [Test]
        public void Parse_refuses_a_layout_without_a_kit_name()
        {
            Assert.Throws<ArgumentException>(() => RoomKitLayout.Parse("{}"));
        }

        [Test]
        public void A_card_keeps_its_drawings_shape()
        {
            Vector3 scale = RoomKitLayout.CardScale(12f, 1536, 1024);

            Assert.That(scale, Is.EqualTo(new Vector3(12f, 8f, 1f)));
        }

        [Test]
        public void A_card_stands_on_its_bottom_edge()
        {
            RoomKitCard card = RoomKitLayout.Parse(Json).Cards[0];

            Vector3 centre = RoomKitLayout.CardCentre(card, new Vector3(12f, 8f, 1f));

            Assert.That(centre, Is.EqualTo(new Vector3(1.5f, 4.25f, 3.6f)));
        }

        [Test]
        public void The_floor_repeats_once_per_tile()
        {
            RoomKitFloor floor = RoomKitLayout.Parse(Json).Floor;

            Assert.That(RoomKitLayout.FloorTiling(floor), Is.EqualTo(new Vector2(4f, 2.4f)));
        }
    }
}
