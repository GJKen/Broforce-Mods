# 实战地图对象名称

入口：Test Mod →“地图编辑器增强”→“实战地图对象名称”。开启显示，或绑定“显示／隐藏名称”快捷键。默认关闭，快捷键默认未绑定；开关和绑定会保存。

实际游玩或编辑器试玩时，显示屏幕内地图物件的名称、变体和作者标签。标注随物件移动，移出屏幕或被移除后不再显示。语言沿用[语言设置](LANGUAGE.md)，编辑器编辑状态继续使用原生名称显示。

标注覆盖地图中登记的敌人、炮塔、装饰等物件。地形方块及额外生成、未登记为地图物件的单位不逐个标注。

## API

通用前提见[运行时 API](DEVELOPMENT.md#运行时-api)。

```csharp
TestMod.Plugin.SetMapObjectNamesVisible(true)
TestMod.Plugin.SetMapObjectNamesVisible(false)
```
