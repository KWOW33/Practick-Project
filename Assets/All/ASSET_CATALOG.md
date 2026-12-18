# Каталог моделей демо-сцены

| Зона | Модель | Роль в сцене | Примечание |
| --- | --- | --- | --- |
| Monolith | ConcreteFrame, ApartmentModule | Монолитный и жилой корпуса | Исходные FBX и PBR-карты |
| Monolith | TowerCraneKB403 | Рельсовый кран у каркаса | Отдельный поворотный верх, автор Randonavt, CC BY |
| Camp | SiteOfficeCabin, QCLabCabin | Прорабская и лаборатория | Лаборатория во втором архиве |
| Storage | FormworkStorageYard, FormworkPanelStack | Склад под навесом и щиты | Щиты во втором архиве |
| Vehicles | WheelLoader, KrazMixer, KrazDumpTruck | Техника на площадке | КрАЗы с однотонными номерами |
| Vehicles | ConcreteMixerGenerated | Альтернативный миксер | Во втором архиве, не выставлен в главной сцене |
| Roadworks | AsphaltPaver | Ремонт проезда | Размещён у ремонтной зоны |
| SiteAccess | AnimatedBarrier | Управляемый шлагбаум | Префаб создаётся редактором |
| SiteAccess | SecurityCheckpoint, SiteEntranceCheckpoint | Исходные варианты КПП | Во втором архиве, не выставлены в главной сцене |
| Monolith, Storage, Workshop, SiteAccess, Roadworks, Camp, Tools, Infrastructure | CP_* | 33 самостоятельных предмета строительной площадки | Из набора Oxygen3D, общая 2K-текстура, CC BY |

Каждый FBX лежит в `Zone/Models/Name/`, карты в `Zone/Textures/Name/`, общая текстура реквизита — в `Shared/`. Unity-материалы и префабы создаются рядом в `Zone/Materials/` и `Zone/Prefabs/`. Атрибуция нового реквизита находится в корневом `CREDITS.md`. Лицензии на сторонние модели КрАЗ должны быть проверены до публичного распространения.
