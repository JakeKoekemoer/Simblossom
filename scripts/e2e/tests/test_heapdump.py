import unittest

from sbtest import heapdump


class HeapPartsTests(unittest.TestCase):
    def test_a_type_belongs_to_the_game_part_named_in_its_generic_arguments(self):
        self.assertEqual(heapdump.part_of("System.Collections.Generic.Dictionary.Entry<System.String,Simblossom.Rendering.Svg.DrawList>[]"),
                         "Art: SVG documents and draw lists")
        self.assertEqual(heapdump.part_of("MeltySynth.PresetRegion"), "Audio: SoundFont (MeltySynth)")
        self.assertEqual(heapdump.part_of("Microsoft.Maui.Controls.Label"), "MAUI: views, handlers and layout")
        self.assertEqual(heapdump.part_of("Simblossom.App.Screens.Day.KitchenScreen"), "App: screens and panels")

    def test_plain_runtime_types_fall_into_their_own_rows(self):
        self.assertEqual(heapdump.part_of("System.String"), "Strings")
        self.assertEqual(heapdump.part_of("System.Int16[]"), "Int16 arrays (the SoundFont's samples)")
        self.assertEqual(heapdump.part_of("System.Collections.Generic.List<System.Int32>"), ".NET runtime and collections")

    def test_size_buckets_are_taken_off_and_merged(self):
        rows = heapdump.rows([{"type": "System.Int16[] (Bytes > 10M)", "bytes": 30, "count": 1},
                              {"type": "System.Int16[]", "bytes": 2, "count": 5}])
        self.assertEqual(rows, [{"type": "System.Int16[]", "bytes": 32, "count": 6}])

    def test_the_parts_table_adds_up_and_puts_the_biggest_first(self):
        table = heapdump.parts([{"type": "MeltySynth.SoundFont", "bytes": 80, "count": 2},
                                {"type": "Microsoft.Maui.Controls.Border (Bytes > 1K)", "bytes": 15, "count": 3},
                                {"type": "[no game, MAUI or Android owner]", "bytes": 5, "count": 9}], total=100)
        self.assertEqual([p["part"] for p in table], ["Audio: SoundFont (MeltySynth)", "MAUI: views, handlers and layout", "Runtime, unowned"])
        self.assertEqual([p["share"] for p in table], [80.0, 15.0, 5.0])
        self.assertEqual(table[1]["top"][0]["type"], "Microsoft.Maui.Controls.Border")


if __name__ == "__main__":
    unittest.main()
