====================================
HEAD DISSOLVE SHADER - ИНСТРУКЦИЯ
====================================

НАЗНАЧЕНИЕ:
Шейдер для эффекта постепенного появления головы в HeadSpawner.
Использует URP (Universal Render Pipeline) с поддержкой освещения.

====================================
КАК НАСТРОИТЬ:
====================================

1. СОЗДАНИЕ МАТЕРИАЛА:
   - ПКМ в Project → Create → Material
   - Назовите материал "HeadDissolveMat"
   - В Inspector выберите Shader → Queen → HeadDissolve

2. НАСТРОЙКА МАТЕРИАЛА:

   [Base]
   • Base Color - основной цвет меша (без текстуры)
   • Base Map - опциональная текстура (можно оставить белой)

   [Dissolve Effect]
   • Dissolve Amount (0-1) - прогресс появления
     0 = полностью невидимый
     1 = полностью видимый
   • Dissolve Direction - направление растворения
     (0,1,0) = снизу вверх
     (0,-1,0) = сверху вниз
   • Dissolve Spread - плавность перехода растворения

   [Edge Effect]
   • Edge Color - цвет светящихся краёв при появлении
   • Edge Width - ширина цветного края
   • Edge Emission - яркость свечения краёв

   [Surface Properties]
   • Smoothness - гладкость поверхности
   • Metallic - металличность

3. ПРИМЕНЕНИЕ К HEAD PREFAB:
   - Откройте Head prefab
   - Примените материал HeadDissolveMat ко всем Mesh Renderer
   - Добавьте компонент HeadSpawner на корень префаба

4. НАСТРОЙКА HEADSPAWNER:

   [Spawn Settings]
   • Spawn Delay - задержка перед появлением
   • Spawn Duration - длительность эффекта появления
   • Top To Bottom - TRUE для сверху вниз, FALSE для снизу вверх

   [Mesh Renderers]
   • Mesh Renderers - список рендереров (заполнится автоматически)
   • Delay Between Meshes - задержка между появлением разных мешей

   [Shader Properties]
   • Dissolve Property Name: "_DissolveAmount"
   • Edge Color Property Name: "_EdgeColor"
   • Edge Width Property Name: "_EdgeWidth"
   • Base Color Property Name: "_BaseColor"

   [Sound]
   • Spawn Sounds - список звуков для проигрывания после появления
   • Play Sound After Spawn - включить звук
   • Sound Delay After Spawn - задержка перед звуком

   [Base Color]
   • Base Color - цвет меша (должен совпадать с материалом)

====================================
SHADER PROPERTIES (для скрипта):
====================================

Свойство              | Тип    | Описание
---------------------|--------|----------------------------------
_DissolveAmount      | Float  | 0-1, прогресс появления
_BaseColor           | Color  | Базовый цвет меша
_EdgeColor           | Color  | Цвет светящихся краёв
_EdgeWidth           | Float  | Ширина цветного края
_EdgeEmission        | Float  | Яркость свечения края
_DissolveDirection   | Vector | Направление растворения
_DissolveSpread      | Float  | Плавность перехода
_Smoothness          | Float  | Гладкость (0-1)
_Metallic            | Float  | Металличность (0-1)
_BaseMap             | Texture| Опциональная текстура

====================================
ПРИМЕР ИСПОЛЬЗОВАНИЯ:
====================================

1. Создайте материал с шейдером Queen/HeadDissolve
2. Установите Base Color = красный (1, 0, 0, 1)
3. Установите Edge Color = циан (0, 1, 1, 1)
4. Установите Edge Width = 0.1
5. Установите Dissolve Amount = 0 (невидимый)
6. Примените к Head prefab
7. Добавьте HeadSpawner компонент
8. Запустите игру - голова появится с эффектом растворения

====================================
НАПРАВЛЕНИЯ DISSOLVE:
====================================

Направление      | Vector      | Эффект
----------------|-------------|------------------
Снизу вверх     | (0, 1, 0)   | Появляется снизу
Сверху вниз     | (0, -1, 0)  | Появляется сверху
Слева направо   | (1, 0, 0)   | Появляется слева
Справа налево   | (-1, 0, 0)  | Появляется справа
Спереди назад   | (0, 0, 1)   | Появляется спереди
Сзади вперёд    | (0, 0, -1)  | Появляется сзади

====================================
ТЕХНИЧЕСКИЕ ДЕТАЛИ:
====================================

• Pipeline: Universal Render Pipeline (URP)
• Lighting: Full PBR с поддержкой теней
• Passes: ForwardLit, ShadowCaster, DepthOnly
• VR Ready: Поддержка стерео рендеринга
• Instancing: Поддержка GPU Instancing
• Fog: Поддержка Unity Fog

====================================
СОВМЕСТИМОСТЬ:
====================================

✓ Unity 2021.3+ (URP 14.0+)
✓ VR (XR)
✓ Mobile (оптимизировано)
✓ PC / Console
✓ Shadows & Lighting
✓ Post-Processing

====================================
