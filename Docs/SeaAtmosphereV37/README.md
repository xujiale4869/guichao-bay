# 归潮湾 v45 · 草海羽化与近岸水面恢复

Windows 构建入口为 `Builds/SeaAtmosphereV37/Guichao-SeaAtmosphereV37.exe`。本地构建后，保留可执行文件及同目录的数据和运行库。

- 草海保持多层壳层。草坡采用受光、主调、根部三阶翠绿，木屋、灯塔和栈桥周边逐渐压低草高与密度，开阔花坡保留暖金野花。
- 近岸恢复早期 v44.4 的折射变化和浅水焦散，以及清晰的海草、珊瑚和礁盘层次。展示画面保留当前草海和岸线。

## Windows 1080p 实机验收

本次在原生 1920×1080 下通过全部 318 项检查。下表帧率为各场景平均值，P95 为帧时间。

| 场景 | 平均 FPS | P95 帧时间 |
| --- | ---: | ---: |
| 外海全景航行 | 97.56 | 13.96 ms |
| 海湾营造俯瞰 | 99.24 | 13.50 ms |
| 内湾动态航行（480 帧） | 92.91 | 14.75 ms |

[全量验收报告](result.json) · [动态航行数据](sailing-v45.json) · [大气光学数据](atmosphere-result.json)

## 实机截图

![海岸航行全景](preview.jpg)

- [海湾营造俯瞰](26-v45-island-planning.jpg) · [海岸航行全景](27-v45-coast-panorama.jpg) · [水面恢复同机位对比](28-v45-water-restore-comparison.jpg)
- [渔村全景](24-v45-village-panorama.jpg) · [酒馆与庭院草地](25-v45-courtyard-maple.jpg) · [灯塔草海](17-v44-velvet-grass-wave.jpg) · [晴空花坡](18-v441-golden-meadow.jpg)
