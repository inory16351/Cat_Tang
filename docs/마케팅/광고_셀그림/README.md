# 광고 셀 애니메이션 중간 그림 프롬프트

광고 V12의 어색한 셀 동작을 고치기 위한 그림입니다. 한 동작의 모든 장을 시트 한 장에 같이 그립니다.

## 만드는 방법

1. 프롬프트마다 새 채팅을 열고, 적힌 참고 그림을 **순서대로** 첨부한 뒤 프롬프트를 붙여 넣습니다.
2. 가로 16:9, 가능한 한 큰 크기로 만들고 원본 파일을 저장합니다. 화면 캡처는 쓰지 않습니다.
3. 아래 파일명으로 [`결과`](결과/) 폴더에 넣어 커밋합니다.

| 그림 | 첨부할 참고 그림 | 저장할 파일명 |
| --- | --- | --- |
| 1. 달리기 | [`0_style.png`](참고/0_style.png), [`1_run.png`](참고/1_run.png) | `결과/1_run.png` |
| 2. 쓰러지기 | [`0_style.png`](참고/0_style.png), [`2_fall.png`](참고/2_fall.png) | `결과/2_fall.png` |
| 3. 일어나 쌍권총 쏘기 | [`0_style.png`](참고/0_style.png), [`3_rise.png`](참고/3_rise.png) | `결과/3_rise.png` |
| 4. 미끄러지기 | [`1_run.png`](참고/1_run.png), [`4_slide.png`](참고/4_slide.png) | `결과/4_slide.png` |
| 5. 미끄러지기 배경 | [`4_slide.png`](참고/4_slide.png) | `결과/5_slidebg.png` |

## 다시 뽑아야 하는 그림

- 그림 수가 8장(4번은 6장)이 아니거나 서로 겹친 것
- 발, 모자, 총이 잘린 것
- 장마다 고양이 크기나 얼굴이 눈에 띄게 다른 것

배경 초록색이 조금 고르지 않은 정도는 편집할 때 정리할 수 있습니다. 먼저 1번만 만들어 그림체가 맞는지 확인해도 됩니다.

## 1. 달리기

첨부: [`0_style.png`](참고/0_style.png), [`1_run.png`](참고/1_run.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the cat gunslinger from the attached images. Image 1 is the art style, image 2 is the exact character model. Keep the same bold black ink outlines, flat cel shading with hatching and gold rim light.

Exactly 8 full-body drawings in a grid of 4 columns and 2 rows, read left to right, top to bottom. It is one full run cycle, sprinting straight toward the viewer, one paw holding the hat in every drawing:
1. right boot planted in front, close to the viewer
2. pushing off, body low
3. in the air, knees gathering
4. left knee coming up
5. left boot planted in front, close to the viewer
6. pushing off, body low
7. in the air, knees gathering
8. right knee coming up

The coat and scarf wave a little further in each drawing. Neighbouring drawings differ only slightly. Same head size, hat, face, coat, scale and line weight in all 8. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 2. 쓰러지기

첨부: [`0_style.png`](참고/0_style.png), [`2_fall.png`](참고/2_fall.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the cat gunslinger from the attached images. Image 1 is the art style, image 2 is the exact character model. Keep the same bold black ink outlines, flat cel shading with hatching and gold rim light.

Exactly 8 full-body drawings in a grid of 4 columns and 2 rows, read left to right, top to bottom. Side view, head on the right, feet on the left. The cat is bare-headed: NO hat and NO gun in any drawing. He is knocked backwards and falls:
1. hit, back arching, eyes squeezed shut
2. feet leaving the ground, arms flung forward
3. in the air, tilted halfway back
4. in the air, horizontal on his back, arms up
5. shoulders dropping lower than his feet
6. back touches the ground, legs still up
7. legs dropping, small bounce
8. lying flat on his back, arms spread, eyes closed

Neighbouring drawings differ only slightly. Same head size, face, coat, scale and line weight in all 8. No blood or wounds. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 3. 일어나 쌍권총 쏘기

첨부: [`0_style.png`](참고/0_style.png), [`3_rise.png`](참고/3_rise.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the cat gunslinger from the attached images. Image 1 is the art style, image 2 is the exact character model. Keep the same bold black ink outlines, flat cel shading with hatching and gold rim light.

Exactly 8 full-body drawings in a grid of 4 columns and 2 rows, read left to right, top to bottom. Front view, facing the viewer:
1. crouching, one paw on the ground
2. legs tensing, body even lower
3. springing up, coat flaring
4. in the air, paws grabbing both holstered revolvers
5. landing with legs wide, revolvers half drawn
6. both golden revolvers thrust toward the viewer
7. recoil, the revolver on the left side of the drawing kicked upward
8. recoil, the revolver on the right side of the drawing kicked upward

Neighbouring drawings differ only slightly. Same head size, hat, face, coat, scale and line weight in all 8. No muzzle flash or smoke. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 4. 미끄러지기

첨부: [`1_run.png`](참고/1_run.png), [`4_slide.png`](참고/4_slide.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the cat gunslinger from the attached images. Image 1 is the exact character model, image 2 is the art style and the key pose of the slide. Draw only the cat: no scythe, no reaper, no scenery.

Exactly 6 full-body drawings in a grid of 3 columns and 2 rows, read left to right, top to bottom. Side view, moving to the right, knees leading and head trailing:
1. sprinting to the right, leaning forward
2. dropping onto his knees
3. sliding on his knees, torso starting to lean back
4. sliding, torso leaned far back almost horizontal, face to the sky, a golden revolver in each paw
5. same pose as 4, coat and scarf streaming further to the left
6. snapping upright again, still on his knees, both revolvers aimed to the right

Neighbouring drawings differ only slightly. Same head size, hat, face, coat, scale and line weight in all 6. No dust or muzzle flash. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 5. 미끄러지기 배경

첨부: [`4_slide.png`](참고/4_slide.png)

```text
Edit the attached image. Remove the cat completely, with his guns, muzzle flashes and dust. Remove the whole golden scythe with its gear and handle. Paint in the scenery that would be behind them.

Keep the hooded giant with burning eyes at the top, now with empty hands. Keep the western buildings, canyon, bridge and red sky exactly as they are. The lower half becomes empty dusty ground.

Same framing, colours, lighting, bold ink outlines and cel shading. Wide 16:9. No text or borders.
```
