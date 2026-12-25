from pathlib import Path

from PIL import Image

from tools.imagery import backup


def test_tiles_land_in_the_right_place():
    def tile(row, column):
        return Image.new("RGB", (512, 512), (50 * column, 100 * row, 0))

    whole = backup.join(tile)
    assert whole.size == (2048, 1024)
    # 36 degrees is half a tile: the middle of the first tile, then of the last tile in the second row.
    for longitude, latitude, color in ((-144, 54, (0, 0, 0)), (144, -18, (200, 100, 0)), (0, -80, (100, 200, 0))):
        x, y = (longitude + 180) / 360 * 2048, (90 - latitude) / 180 * 1024
        assert whole.getpixel((int(x), int(y))) == color


def test_shipped_picture_is_the_earth():
    picture = Image.open(backup.OUTPUT).convert("RGB")
    assert picture.size == backup.SIZE

    def color(longitude, latitude):
        return picture.getpixel((int((longitude + 180) / 360 * 2048), int((90 - latitude) / 180 * 1024)))

    sahara, pacific, antarctica = color(10, 23), color(-140, 0), color(90, -80)
    assert sahara[0] > sahara[2] + 40
    assert pacific[2] > pacific[0] + 20
    assert min(antarctica) > 180
