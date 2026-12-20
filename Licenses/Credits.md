# «Волнолом» · источники

Модели оружия игрока, модулей, снаряжения, дрона и вертолёта созданы для этого проекта в Blender. Скрипты построения находятся в Tools/models.py и Tools/arsenal.py. Архитектура станции и геометрия моря создаются инструментами из Assets/Editor.

## Звук и постановка в версии 1.0

Реплики пилота и механика написаны для «Волнолома» и синтезированы локально с помощью [Piper](https://github.com/OHF-Voice/piper1-gpl). В проект включены готовые записи с обработкой под радиосвязь. Для запуска игры не нужны модели, программы синтеза речи и интернет.

- Пилот использует [ru_RU-denis-medium](https://huggingface.co/rhasspy/piper-voices/blob/929396f9d01ab9078f9c29ef519c25d9d4940258/ru/ru_RU/denis/medium/MODEL_CARD).
- Механик использует [ru_RU-dmitri-medium](https://huggingface.co/rhasspy/piper-voices/blob/929396f9d01ab9078f9c29ef519c25d9d4940258/ru/ru_RU/dmitri/medium/MODEL_CARD).

В карточках обеих голосовых моделей указана лицензия CC0 для исходных наборов записей. Модели взяты из репозитория [rhasspy/piper-voices](https://huggingface.co/rhasspy/piper-voices/tree/929396f9d01ab9078f9c29ef519c25d9d4940258). Дождь, гром, механизмы, разрушение стекла и щитов синтезированы в `Tools/soundscape.py`. Служебный блок, резервные насосы и катер построены в `Assets/Editor/Intake.cs`. Геометрия мыса, маяка, ледокола и конвоя для 2.0 создаётся в `Assets/Editor/North.cs` и `Assets/Editor/Drift.cs`. Новые реплики в 2.0 синтезированы теми же двумя голосами.

## Бойцы, руки и механика оружия в версии 0.3

- [Toolbench, Low-poly Squad Kit 1.0](https://toolbenchdev.com/gamedev/cc0-game-assets/low-poly-squad-kit/). Файлы figure.glb и weapon_rifle.glb, базовая сетка и скелет бойца, винтовка охраны, десять анимаций. Установлены новые материалы, броня, шлем с визором и снаряжение. Анимации конвертированы в клипы Unity. [CC0 1.0](Toolbench-CC0.txt).
- [para, fps arms (rigged only)](https://opengameart.org/content/fps-arms-rigged-only), исходная сетка MakeHuman. Использована [подготовленная версия Zee](https://github.com/zees-games/zee-dot-weapons/tree/main/assets/arms) под CC0. Скелет переведён в систему координат проекта, добавлены зеркальная левая рука, материалы перчаток, защитные накладки и процедурные движения. [Пояснения к исходной модели](FirstPersonArm.txt).
- [SpringySpringo, Gun reload sounds](https://opengameart.org/content/gun-reload-sounds), CC0. Из трёх записей выделены события извлечения и установки магазина и работы затвора.
- [zer0_sol, Shotgun Reload Sound effects](https://opengameart.org/content/shotgun-reload-sound-effects), CC0. Использованы фрагменты Subsequent Shells и Rack. Обработка звука описана в Tools/mechanics.py.

## Poly Haven

[Лицензия CC0](https://polyhaven.com/en/license) распространяется на приведённые ниже модели, текстуры и панораму. Из исходных glTF взята геометрия, в Unity настроены материалы и коллизии.

- Небо [Industrial Sunset (Pure Sky)](https://polyhaven.com/a/industrial_sunset_puresky) в HDR 4K.
- Груз и оборудование [Old Military Crate](https://polyhaven.com/a/old_military_crate), [Barrel 03](https://polyhaven.com/a/barrel_03), [Propane Tank](https://polyhaven.com/a/propane_tank), [Industrial Container](https://polyhaven.com/a/industrial_pastic_container), [Portable Generator](https://polyhaven.com/a/portable_generator), [Power Box 01](https://polyhaven.com/a/power_box_01), [Utility Box 02](https://polyhaven.com/a/utility_box_02), [Concrete Road Barrier 02](https://polyhaven.com/a/concrete_road_barrier_02).
- Поверхности [Concrete Wall 008](https://polyhaven.com/a/concrete_wall_008), [Concrete Floor Worn 02](https://polyhaven.com/a/concrete_floor_worn_02), [Hangar Concrete Floor](https://polyhaven.com/a/hangar_concrete_floor), [Rusty Metal 04](https://polyhaven.com/a/rusty_metal_04), [Metal Plate 02](https://polyhaven.com/a/metal_plate_02), [Box Profile Metal Sheet](https://polyhaven.com/a/box_profile_metal_sheet), [Corrugated Iron 02](https://polyhaven.com/a/corrugated_iron_02), [Denim Fabric 05](https://polyhaven.com/a/denim_fabric_05), [Leather White](https://polyhaven.com/a/leather_white).

## Морское оборудование и скалы в 3.0

Модели закрытой спасательной шлюпки, лебёдки, блока манометров и манжеты созданы для «Волнолома» в Blender. Исходная сцена находится в `Tools/Marine.blend`, скрипт сборки в `Tools/marine.py`.

Из [Poly Haven](https://polyhaven.com/license) взяты ресурсы CC0.

- Модели [Coast Rocks 02](https://polyhaven.com/a/coast_rocks_02), [Boulder 01](https://polyhaven.com/a/boulder_01), [Rock 07](https://polyhaven.com/a/rock_07), [Lifebuoy](https://polyhaven.com/a/lifebuoy) и [Tool Cart](https://polyhaven.com/a/tool_cart). Для игры подготовлены два уровня детализации каждой модели.
- Наборы текстур [Rock Face 03](https://polyhaven.com/a/rock_face_03), [Blue Metal Plate](https://polyhaven.com/a/blue_metal_plate) и [Rusty Painted Metal](https://polyhaven.com/a/rusty_painted_metal). Карта эмали получена из синей металлической пластины. Каналы карт материалов преобразованы для Unity URP.

## Звук и шрифты

- Kenney, CC0. Из наборов [Impact Sounds](https://kenney.nl/assets/impact-sounds), [Sci-fi Sounds](https://kenney.nl/assets/sci-fi-sounds) и [Interface Sounds](https://kenney.nl/assets/interface-sounds) взяты шаги, звуки металла, взрывы и электронные сигналы. В выстрелах используется один металлический удар. Прибой, музыка, шум винта и остальные слои выстрелов синтезированы в Tools/prepare.py.
- [Oswald](https://github.com/google/fonts/tree/main/ofl/oswald), [Inter](https://github.com/google/fonts/tree/main/ofl/inter), [IBM Plex Mono](https://github.com/google/fonts/tree/main/ofl/ibmplexmono) поставляются по SIL Open Font License 1.1. Тексты лицензий находятся рядом с этим файлом. Для Oswald и Inter экспортированы статические начертания из вариативных шрифтов.
