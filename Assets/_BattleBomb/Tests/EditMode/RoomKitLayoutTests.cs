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
            "\"_floor\":{\"_piece\":\"floor\",\"_file\":\"floor.png\",\"_bottom\":0.25,\"_width\":10,\"_depth\":6,\"_tile\":2.5}," +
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
            RoomKitCard wall = RoomKitLayout.Parse(Json).Cards[0];
            Vector3 scale = RoomKitLayout.CardScale(wall, 1536, 1024);

            Assert.That(scale, Is.EqualTo(new Vector3(12f, 8f, 1f)));
            Assert.That(RoomKitLayout.CardTiling(wall, scale, 1536, 1024), Is.EqualTo(Vector2.one));
        }

        [Test]
        public void A_card_stands_on_its_bottom_edge()
        {
            RoomKitCard card = RoomKitLayout.Parse(Json).Cards[0];

            Vector3 centre = RoomKitLayout.CardCentre(card, new Vector3(12f, 8f, 1f));

            Assert.That(centre, Is.EqualTo(new Vector3(1.5f, 4.25f, 3.6f)));
        }

        [Test]
        public void A_card_with_a_depth_lies_flat_and_repeats_both_ways()
        {
            RoomKitCard floor = RoomKitLayout.Parse(Json).Floor;
            Vector3 scale = RoomKitLayout.CardScale(floor, 1024, 1024);

            Assert.That(scale, Is.EqualTo(new Vector3(10f, 6f, 1f)));
            Assert.That(RoomKitLayout.CardCentre(floor, scale), Is.EqualTo(new Vector3(0f, 0.25f, 0f)));
            Assert.That(RoomKitLayout.CardTiling(floor, scale, 1024, 1024), Is.EqualTo(new Vector2(4f, 2.4f)));
        }

        [Test]
        public void An_upright_card_that_repeats_is_one_drawing_tall()
        {
            RoomKitCard lip = RoomKitLayout.Parse(
                "{\"_kit\":\"TestRoom\",\"_cards\":[{\"_file\":\"lip.png\",\"_width\":20,\"_tile\":5}]}").Cards[0];
            Vector3 scale = RoomKitLayout.CardScale(lip, 1000, 600);

            Assert.That(scale, Is.EqualTo(new Vector3(20f, 3f, 1f)));
            Assert.That(RoomKitLayout.CardTiling(lip, scale, 1000, 600), Is.EqualTo(new Vector2(4f, 1f)));
        }

        [Test]
        public void The_floor_is_centred_unless_it_is_moved_along_the_room()
        {
            Assert.That(RoomKitLayout.Parse(Json).Floor.X, Is.EqualTo(0f));
            Assert.That(RoomKitLayout.Parse(
                "{\"_kit\":\"TestRoom\",\"_floor\":{\"_file\":\"floor.png\",\"_x\":-1.25}}").Floor.X, Is.EqualTo(-1.25f));
        }

        [Test]
        public void An_effect_is_read_with_its_prefab_and_where_it_stands()
        {
            RoomKitLayout layout = RoomKitLayout.Parse(
                "{\"_kit\":\"TestRoom\",\"_effects\":[{\"_prefab\":\"Assets/P/Fire.prefab\",\"_x\":-3.8,\"_y\":0.55,\"_z\":3.55}]}");

            Assert.That(layout.Effects.Length, Is.EqualTo(1));
            Assert.That(layout.Effects[0].Prefab, Is.EqualTo("Assets/P/Fire.prefab"));
            Assert.That(layout.Effects[0].Position, Is.EqualTo(new Vector3(-3.8f, 0.55f, 3.55f)));
        }

        [Test]
        public void A_layout_without_effects_has_none()
        {
            Assert.That(RoomKitLayout.Parse(Json).Effects, Is.Empty);
        }

        [Test]
        public void A_surround_is_read_with_its_span_and_its_two_darks()
        {
            RoomKitSurround surround = RoomKitLayout.Parse(
                "{\"_kit\":\"TestRoom\",\"_surround\":{\"_left\":-30,\"_right\":10,\"_back\":4.5,\"_height\":20,\"_depth\":9," +
                "\"_drop\":1,\"_frontDrop\":8,\"_shadow\":\"#2E2242\",\"_ground\":\"#3A2D52\"}}").Surround;

            Assert.That(surround.Any, Is.True);
            Assert.That(surround.Width, Is.EqualTo(40f));
            Assert.That(surround.CentreX, Is.EqualTo(-10f));
            Assert.That(surround.Back, Is.EqualTo(4.5f));
            Assert.That(surround.Depth, Is.EqualTo(9f));
            Assert.That(surround.Drop, Is.EqualTo(1f));
            Assert.That(surround.FrontDrop, Is.EqualTo(8f));
            Assert.That((Color32)surround.Shadow, Is.EqualTo(new Color32(0x2E, 0x22, 0x42, 0xFF)));
            Assert.That((Color32)surround.Ground, Is.EqualTo(new Color32(0x3A, 0x2D, 0x52, 0xFF)));
        }

        [Test]
        public void A_surrounds_ground_stops_at_its_own_edge_while_its_backdrop_runs_on()
        {
            RoomKitSurround stopped = RoomKitLayout.Parse(
                "{\"_kit\":\"TestRoom\",\"_surround\":{\"_left\":-30,\"_right\":10,\"_groundRight\":5}}").Surround;
            RoomKitSurround open = RoomKitLayout.Parse(
                "{\"_kit\":\"TestRoom\",\"_surround\":{\"_left\":-30,\"_right\":10}}").Surround;

            Assert.That(stopped.Width, Is.EqualTo(40f));
            Assert.That(stopped.GroundWidth, Is.EqualTo(35f));
            Assert.That(stopped.GroundCentreX, Is.EqualTo(-12.5f));
            Assert.That(open.GroundWidth, Is.EqualTo(40f));
        }

        [Test]
        public void A_layout_without_a_surround_has_none()
        {
            Assert.That(RoomKitLayout.Parse(Json).Surround.Any, Is.False);
        }
    }
}
