import unittest

from sbtest import planner


def st(season="Spring", day=1, **kw):
    s = {"date": {"season": season, "day": day}, "seeds": [], "shelf": [], "plots": [], "objectives": [], "slips": [], "requests": []}
    s.update(kw)
    return s


class PlannerTests(unittest.TestCase):
    def test_a_crop_must_fit_the_season_and_the_days_left(self):
        self.assertTrue(planner.fits_season("lettuce", st("Spring", 1)))
        self.assertFalse(planner.fits_season("lettuce", st("Summer", 1)))
        self.assertFalse(planner.fits_season("pumpkin", st("Autumn", 20)))  # 13 days, 8 left

    def test_a_crop_that_also_grows_next_season_fits_at_the_end_of_this_one(self):
        self.assertTrue(planner.fits_season("turnip", st("Autumn", 28)))   # Autumn and Winter: it keeps growing in Winter
        self.assertTrue(planner.fits_season("carrot", st("Autumn", 26)))
        self.assertFalse(planner.fits_season("lettuce", st("Autumn", 28)))  # Spring and Autumn: Winter is not one of its seasons

    def test_summer_with_a_level_one_shelf_has_nothing_to_buy(self):
        shelf = [{"id": "turnip", "seed": True, "price": 8}, {"id": "lettuce", "seed": True, "price": 10}]
        self.assertIsNone(planner.best_to_buy(st("Summer", 3, shelf=shelf), 500, 8))

    def test_best_to_buy_stays_in_budget(self):
        shelf = [{"id": "turnip", "seed": True, "price": 8}, {"id": "potato", "seed": True, "price": 12}, {"id": "lettuce", "seed": True, "price": 10}]
        pick = planner.best_to_buy(st("Spring", 2, shelf=shelf), 30, 8)
        self.assertIsNotNone(pick)
        self.assertLessEqual(pick[1] * {"turnip": 8, "potato": 12, "lettuce": 10}[pick[0]], 30)

    def test_story_objectives_load(self):
        ch = planner.chapters()
        self.assertEqual(ch["c1g"]["predicate"]["type"], "PayLease")
        self.assertEqual(len([k for k in ch]), 33)


if __name__ == "__main__":
    unittest.main()
