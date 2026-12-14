from pathlib import Path
from PIL import Image, ImageDraw

root = Path(r'C:/Users/Kevin/EDRARH/Docs/Phase9/DungeonInteriors_20261203_01/Captures')
source = root / 'final-20261204T145238900'
for dungeon in range(1, 5):
    canvas = Image.new('RGB', (1440, 894), '#101617')
    draw = ImageDraw.Draw(canvas)
    for index, path in enumerate(sorted(source.glob(f'D{dungeon}-*.png'))):
        x, y = (index % 3) * 480, (index // 3) * 298
        with Image.open(path) as original:
            canvas.paste(original.resize((480, 270)), (x, y))
        draw.text((x + 8, y + 277), path.name, fill='white')
    canvas.save(root / f'Final-D{dungeon}-contact.png')
