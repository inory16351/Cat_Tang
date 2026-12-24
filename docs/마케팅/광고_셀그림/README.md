# 광고 셀 애니메이션 중간 그림 프롬프트

광고의 어색한 셀 동작을 고치기 위한 그림입니다. 한 동작의 모든 장을 시트 한 장에 같이 그립니다.

- **1차 (1~5번):** 완료. 광고 V13에 들어갔습니다.
- **2차 (6~20번):** [새로 필요한 그림](#2차-새로-필요한-그림)

## 만드는 방법

1. 프롬프트마다 새 채팅을 열고, 적힌 참고 그림을 **순서대로** 첨부한 뒤 프롬프트를 붙여 넣습니다.
2. 가로 16:9, 가능한 한 큰 크기로 만들고 원본 파일을 저장합니다. 화면 캡처는 쓰지 않습니다.
3. 아래 파일명으로 [`결과`](결과/) 폴더에 넣어 커밋합니다.

### 1차 (완료)

| 그림 | 첨부할 참고 그림 | 저장할 파일명 |
| --- | --- | --- |
| 1. 달리기 | [`0_style.png`](참고/0_style.png), [`1_run.png`](참고/1_run.png) | `결과/1_run.png` |
| 2. 쓰러지기 | [`0_style.png`](참고/0_style.png), [`2_fall.png`](참고/2_fall.png) | `결과/2_fall.png` |
| 3. 일어나 쌍권총 쏘기 | [`0_style.png`](참고/0_style.png), [`3_rise.png`](참고/3_rise.png) | `결과/3_rise.png` |
| 4. 미끄러지기 | [`1_run.png`](참고/1_run.png), [`4_slide.png`](참고/4_slide.png) | `결과/4_slide.png` |
| 5. 미끄러지기 배경 | [`4_slide.png`](참고/4_slide.png) | `결과/5_slidebg.png` |

## 다시 뽑아야 하는 그림

- 그림 수가 표와 다르거나 서로 겹친 것
- 발, 모자, 총이 잘린 것
- 장마다 고양이 크기나 얼굴이 눈에 띄게 다른 것
- 13~20번에서 구도, 얼굴, 배경이 원래 그림과 눈에 띄게 달라진 것

배경 초록색이 조금 고르지 않은 정도는 편집할 때 정리할 수 있습니다.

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

---

# 2차: 새로 필요한 그림

V13에서 아직 그림 수가 부족한 장면과, 더 길게 보여줄 미끄러지기에 필요한 그림입니다. 만드는 방법과 다시 뽑는 기준은 위와 같습니다. 마지막에 시계가 째깍거리는 장면은 광고에서 빼기로 해서 그림이 필요하지 않습니다.

★가 많을수록 바꿨을 때 효과가 큽니다. 나눠서 올릴 때는 ★★★부터 만듭니다.

| 그림 | 우선순위 | 그림 수 | 첨부할 참고 그림 (순서대로) | 저장할 파일명 |
| --- | --- | --- | --- | --- |
| 6. 미끄러지기 추가 동작 | ★★★ | 6장짜리 시트 | [`결과/4_slide.png`](결과/4_slide.png) | `결과/6_slide_more.png` |
| 7. 깨어나기 | ★★★ | 8장짜리 시트 | [`참고/0_style.png`](참고/0_style.png), [`참고/7_wake.png`](참고/7_wake.png) | `결과/7_wake.png` |
| 8. 거인들 앞에서 총 뽑기 | ★★ | 6장짜리 시트 | [`참고/0_style.png`](참고/0_style.png), [`참고/8_back.png`](참고/8_back.png) | `결과/8_back.png` |
| 9. 마을 남자 | ★ | 6장짜리 시트 | [`참고/9_folk.png`](참고/9_folk.png) | `결과/9_man.png` |
| 10. 마을 여자 | ★ | 6장짜리 시트 | [`참고/9_folk.png`](참고/9_folk.png) | `결과/10_lady.png` |
| 11. 마을 아이 | ★ | 6장짜리 시트 | [`참고/9_folk.png`](참고/9_folk.png) | `결과/11_boy.png` |
| 12. 시계가 돌며 날아가기 | ★★ | 8장짜리 시트 | [`참고/12_spin.png`](참고/12_spin.png) | `결과/12_spin.png` |
| 13. 시계로 손 뻗기: 시작 | ★★★ | 한 장면 | [`참고/13_reach.png`](참고/13_reach.png) | `결과/13_reach_a.png` |
| 14. 시계로 손 뻗기: 끝까지 | ★★★ | 한 장면 | [`참고/13_reach.png`](참고/13_reach.png), [`참고/14_grab.png`](참고/14_grab.png) | `결과/14_reach_b.png` |
| 15. 시계로 손 뻗기: 닿음 | ★★★ | 한 장면 | [`참고/13_reach.png`](참고/13_reach.png), [`참고/14_grab.png`](참고/14_grab.png) | `결과/15_reach_c.png` |
| 16. 시계를 쥔 채 펄럭임 | ★★ | 한 장면 | [`참고/14_grab.png`](참고/14_grab.png) | `결과/16_grab_b.png` |
| 17. 장전: 총알이 들어감 | ★★ | 한 장면 | [`참고/17_load_a.png`](참고/17_load_a.png) | `결과/17_load_b.png` |
| 18. 장전: 밀어 넣음 | ★★ | 한 장면 | [`참고/17_load_c.png`](참고/17_load_c.png) | `결과/18_load_c.png` |
| 19. 눈 뜨기: 실눈 | ★★ | 한 장면 | [`참고/19_eyes_closed.png`](참고/19_eyes_closed.png), [`참고/19_eyes_open.png`](참고/19_eyes_open.png) | `결과/19_eyes_a.png` |
| 20. 눈 뜨기: 반쯤 | ★★ | 한 장면 | [`참고/19_eyes_closed.png`](참고/19_eyes_closed.png), [`참고/19_eyes_open.png`](참고/19_eyes_open.png) | `결과/20_eyes_b.png` |

13~20번은 초록 배경 시트가 아니라 **화면 전체를 고치는 그림**입니다. 배경까지 그대로 나와야 합니다.

## 6. 미끄러지기 추가 동작

첨부: [`결과/4_slide.png`](결과/4_slide.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the cat gunslinger from the attached images. The attached image is the exact character model, art style and scale. Keep the same bold black ink outlines, flat cel shading with hatching and gold rim light.

Exactly 6 full-body drawings in a grid of 3 columns and 2 rows, read left to right, top to bottom. Side view, sliding to the right on his knees. It continues from drawing 4 of the attached sheet and ends just before drawing 6:
1. torso leaned far back almost horizontal, face to the sky, a golden revolver in each paw, exactly like drawing 4 of the attached sheet
2. same pose, scarf waving higher, coat hem lifting
3. same pose, scarf waving lower, coat hem settling, eyes following something passing just above his nose
4. still leaned back, head turning to the right, confident smirk
5. torso halfway up, both revolvers swinging forward
6. torso almost upright, both revolvers nearly aimed to the right

Neighbouring drawings differ only slightly. Same head size, hat, face, coat, scale and line weight in all 6. Knees stay in the same place in every cell. No scythe, dust or muzzle flash. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 7. 깨어나기

첨부: [`참고/0_style.png`](참고/0_style.png), [`참고/7_wake.png`](참고/7_wake.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the cat gunslinger from the attached images. Image 1 is the art style, image 2 is the exact character model. Keep the same bold black ink outlines, flat cel shading with hatching and gold rim light.

Exactly 8 full-body drawings in a grid of 4 columns and 2 rows, read left to right, top to bottom. He wakes up on the ground, hat on in every drawing, sitting on the same ground line:
1. curled up asleep on his side
2. same pose, one eye opening
3. head lifting a little
4. pushing up on one elbow
5. propped up on a straight arm
6. swinging upright into sitting, one paw going to his head
7. sitting, paw rubbing his head, eyes narrowed
8. sitting, paw lowered, glaring to the right

Neighbouring drawings differ only slightly. Same head size, hat, face, coat, scale and line weight in all 8. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 8. 거인들 앞에서 총 뽑기

첨부: [`참고/0_style.png`](참고/0_style.png), [`참고/8_back.png`](참고/8_back.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the cat gunslinger from the attached images. Image 1 is the art style, image 2 is the exact character model. Keep the same bold black ink outlines, flat cel shading with hatching and gold rim light.

Exactly 6 full-body drawings in a grid of 3 columns and 2 rows, read left to right, top to bottom. Seen from directly behind, boots planted in the same place in every drawing:
1. standing, arms relaxed
2. paws moving to the holsters
3. paws gripping both revolvers
4. pulling both revolvers out
5. revolvers swinging outward
6. both revolvers held low at his sides, shoulders squared

The scarf blows to the left and waves a little further in each drawing.

Neighbouring drawings differ only slightly. Same head size, hat, face, coat, scale and line weight in all 6. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 9. 마을 남자

첨부: [`참고/9_folk.png`](참고/9_folk.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the old-west gentleman in the brown suit from the attached images. He is the man on the left of the attached image. Keep the same bold black ink outlines, flat cel shading with hatching and gold rim light.

Exactly 6 full-body drawings in a grid of 3 columns and 2 rows, read left to right, top to bottom. His face is hidden in black shadow. He tosses a coin:
1. coin lying in his open palm, other arm relaxed
2. hand dipping
3. thumb flicking, coin just leaving the hand
4. coin above the hand, other hand rising to his hat
5. coin higher, fingers reaching the hat brim
6. coin at its highest point, hand on the hat brim, exactly like the attached image

Neighbouring drawings differ only slightly. Same man, suit, hat, scale and line weight in all 6. Only the man: no woman, boy or cat. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 10. 마을 여자

첨부: [`참고/9_folk.png`](참고/9_folk.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the old-west lady in the teal dress and bonnet from the attached images. She is the woman in the middle of the attached image. Keep the same bold black ink outlines, flat cel shading with hatching and gold rim light.

Exactly 6 full-body drawings in a grid of 3 columns and 2 rows, read left to right, top to bottom. Side view, hurrying to the right. Her face is hidden in black shadow. The feet clearly alternate:
1. right foot forward, basket full of red apples swinging back
2. weight on the right foot, left foot lifting
3. left foot passing, dress swinging
4. left foot forward, basket swinging forward
5. weight on the left foot, basket starting to tip
6. right foot reaching forward, basket tipped, three apples just falling out

Neighbouring drawings differ only slightly. Same woman, dress, bonnet, scale and line weight in all 6. Only the woman: no man, boy or cat. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 11. 마을 아이

첨부: [`참고/9_folk.png`](참고/9_folk.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the old-west boy with the ochre cap from the attached images. He is the boy on the right of the attached image. Keep the same bold black ink outlines, flat cel shading with hatching and gold rim light.

Exactly 6 full-body drawings in a grid of 3 columns and 2 rows, read left to right, top to bottom. Side view, one complete run cycle to the right. His face is hidden in black shadow. The legs clearly alternate:
1. right foot landing in front
2. weight on the right foot, left knee passing
3. in the air after pushing off with the right foot
4. left foot landing in front
5. weight on the left foot, right knee passing
6. in the air after pushing off with the left foot

Neighbouring drawings differ only slightly. Same boy, clothes, cap, scale and line weight in all 6. Only the boy: no man, woman or cat. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 12. 시계가 돌며 날아가기

첨부: [`참고/12_spin.png`](참고/12_spin.png)

```text
Create ONE wide 16:9 image: a 2D animation sprite sheet of the golden pocket watch from the attached image. Keep the same bold black ink outlines, flat cel shading with hatching and gold rim light.

Exactly 8 drawings of the whole watch in a grid of 4 columns and 2 rows, read left to right, top to bottom. The open watch makes one full turn around its vertical axis:
1. front view, lid open on the left, dial on the right
2. turned 45 degrees
3. almost edge-on
4. edge-on
5. back view, plain golden shells
6. back view turned 45 degrees
7. edge-on from the other side
8. almost front view again

Whenever the dial is visible, the hands show one minute to twelve. The inside of the lid is plain cream metal with no picture. The broken chain at the top waves a little further in each drawing.

Neighbouring drawings differ only slightly. Same watch, size, scale and line weight in all 8. No paws or other objects. Drawings do not touch or overlap, and nothing is cropped.

Background: one perfectly flat pure green #00FF00. No shadow, ground, glow, gradient, grid lines, numbers, text or borders.
```

## 13. 시계로 손 뻗기: 시작

첨부: [`참고/13_reach.png`](참고/13_reach.png)

```text
Edit the attached image. It is one frame of a hand-drawn animation, and I need one more drawing for the same shot.

Draw the moment just BEFORE this one: the reaching arm is still bent and pulled back, so the paw is smaller and further from the viewer, with the fingers half closed. The pocket watch is a little further away toward the bottom left corner. No scarf piece lies across his forehead; show dark tabby stripes there. The watch hands show one minute to twelve.

Keep everything else exactly as it is: same framing, position, scale, background, colours, line weight and lighting. Wide 16:9. No text or borders.
```

## 14. 시계로 손 뻗기: 끝까지

첨부: [`참고/13_reach.png`](참고/13_reach.png), [`참고/14_grab.png`](참고/14_grab.png)

```text
Edit image 1. It is one frame of a hand-drawn animation, and I need one more drawing for the same shot.

Image 1 is the frame to edit, image 2 is the frame that comes after it. The arm is fully stretched, the fingers wide open and almost touching the watch. No scarf piece lies across his forehead; show the same dark tabby stripes as in image 2. The watch hands show one minute to twelve.

Keep everything else exactly as it is: same framing, position, scale, background, colours, line weight and lighting. Wide 16:9. No text or borders.
```

## 15. 시계로 손 뻗기: 닿음

첨부: [`참고/13_reach.png`](참고/13_reach.png), [`참고/14_grab.png`](참고/14_grab.png)

```text
Edit image 1. It is one frame of a hand-drawn animation, and I need one more drawing for the same shot.

Draw the in-between of image 1 and image 2: the watch is now against his palm and the fingers are just starting to curl around its rim. His eyes narrow and his mouth is closing. Show the same dark tabby stripes on his forehead as in image 2.

Keep everything else exactly as it is: same framing, position, scale, background, colours, line weight and lighting. Wide 16:9. No text or borders.
```

## 16. 시계를 쥔 채 펄럭임

첨부: [`참고/14_grab.png`](참고/14_grab.png)

```text
Edit the attached image. It is one frame of a hand-drawn animation, and I need one more drawing for the same shot.

Only the scarf, coat hem, tail, watch chain and whiskers flutter into a slightly different wave shape. The paw, watch, face and body do not change.

Keep everything else exactly as it is: same framing, position, scale, background, colours, line weight and lighting. Wide 16:9. No text or borders.
```

## 17. 장전: 총알이 들어감

첨부: [`참고/17_load_a.png`](참고/17_load_a.png)

```text
Edit the attached image. It is one frame of a hand-drawn animation, and I need one more drawing for the same shot.

The paw has moved left: the tip of the bullet is now inside the dark empty chamber of the cylinder and about half of the bullet is still visible. The clock hands on the cylinder stay at one minute to twelve.

Keep everything else exactly as it is: same framing, position, scale, background, colours, line weight and lighting. Wide 16:9. No text or borders.
```

## 18. 장전: 밀어 넣음

첨부: [`참고/17_load_c.png`](참고/17_load_c.png)

```text
Edit the attached image. It is one frame of a hand-drawn animation, and I need one more drawing for the same shot.

Draw the moment just BEFORE this one: one finger is still pressing on the round base of the lower right bullet, which is now fully inside its chamber, and the other fingers are opening. The clock hands on the cylinder stay at one minute to twelve.

Keep everything else exactly as it is: same framing, position, scale, background, colours, line weight and lighting. Wide 16:9. No text or borders.
```

## 19. 눈 뜨기: 실눈

첨부: [`참고/19_eyes_closed.png`](참고/19_eyes_closed.png), [`참고/19_eyes_open.png`](참고/19_eyes_open.png)

```text
Edit image 1. It is one frame of a hand-drawn animation, and I need one more drawing for the same shot.

Image 1 is the frame to edit, image 2 is the final frame of the same shot. Both eyes are open only a narrow slit, glowing gold under heavy lids. The mouth stays neutral. No smoke.

Keep everything else exactly as it is: same framing, position, scale, background, colours, line weight and lighting. Wide 16:9. No text or borders.
```

## 20. 눈 뜨기: 반쯤

첨부: [`참고/19_eyes_closed.png`](참고/19_eyes_closed.png), [`참고/19_eyes_open.png`](참고/19_eyes_open.png)

```text
Edit image 1. It is one frame of a hand-drawn animation, and I need one more drawing for the same shot.

Image 1 is the frame to edit, image 2 is the final frame of the same shot. Both eyes are half open, the lids still lowered, and the mouth is just starting to smirk like in image 2. No smoke.

Keep everything else exactly as it is: same framing, position, scale, background, colours, line weight and lighting. Wide 16:9. No text or borders.
```
