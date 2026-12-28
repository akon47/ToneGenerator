🌏 [ENGLISH](./README.md)

# Tone Generator

오디오 장비의 테스트나 기타 일정한 오디오 신호가 필요한 상황에서 쓸 수 있는 톤 오디오 생성 프로그램 입니다.
슬라이더로 주파수와 볼륨을 조절하거나, 값을 직접 적을 수 있습니다.

## 🖼️ 스크린샷
<p>
  <img src="docs/dark-ko.png" width="360" alt="">
  <img src="docs/light-ko.png" width="360" alt="">
</p>

## ✨ 기능
- 1 Hz ~ 20,000 Hz 의 사인파. 슬라이더는 한 옥타브가 늘 같은 폭이고, 방향키로 1 Hz 씩 움직입니다.
- 켜고 끄거나 값을 바꿀 때 '틱' 하는 소리가 나지 않습니다.
- Windows 의 기본 출력 장치로 재생하고, 장치를 바꾸면 따라갑니다.
- 제목 표시줄의 팔레트 단추에서 밝게 · 어둡게 · 고대비 테마(또는 Windows 설정 따르기)와 유리 배경을 고를 수 있습니다.
- Windows 의 표시 언어에 따라 한국어나 영어로 나옵니다.

## 📥 내려받기
[Releases](https://github.com/akon47/ToneGenerator/releases) 에서 `ToneGenerator_x.y.z_Portable.zip` 을 받아 압축을 풀고 `ToneGenerator.exe` 를 실행합니다. 따로 설치할 것은 없습니다(Windows 10 이상, 64비트).

## 🔨 빌드
[.NET 10 SDK](https://dotnet.microsoft.com/download) 가 필요합니다.
```
dotnet run --project ToneGenerator
dotnet test
```

## 📦 서드 파티 라이브러리
- NAudio: https://github.com/naudio/NAudio

## 🐞 버그 리포트
만약 버그를 발견하신다면 [issues](https://github.com/akon47/ToneGenerator/issues) 로 보고해 주세요.
