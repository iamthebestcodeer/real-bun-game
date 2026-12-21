use fframes::{
    AudioMap, AudioTimestamp::Second, AudioTrack, Clip, Duration, FFramesContext, Frame, Scene,
    Scenes, Svgr, Transform, Video, animation::Easing, svgr, timeline,
};
const INK: &str = "#100921";
const GOLD: &str = "#ffdb53";
const ICE: &str = "#7cf4ff";
const KEYS: &[u8] = include_bytes!("inputs.bin");
const FONT: &str = "Lilita One";
const GAME: &str = "run.mp4";
use fframes::animation::AnimationRuntime;
use std::sync::LazyLock;
static OPEN: LazyLock<AnimationRuntime> =
    LazyLock::new(|| AnimationRuntime::new(0.42, &Easing::EaseInOut));

#[derive(Debug)]
pub struct Trailer {
    hook: Hook,
    play: Run,
    sprint: Run,
    end: Challenge,
}
impl Trailer {
    pub fn new() -> Self {
        Self {
            hook: Hook(Clip::new("clip.mp4", 0.0..2.4)),
            play: Run {
                clip: Clip::new(GAME, 0.8..10.2),
                first: true,
            },
            sprint: Run {
                clip: Clip::new(GAME, 39.0..44.2833333333),
                first: false,
            },
            end: Challenge,
        }
    }
}
impl Video for Trailer {
    const WIDTH: usize = 1280;
    const HEIGHT: usize = 720;
    const FPS: usize = 60;
    fn duration(&self) -> Duration<'_> {
        Duration::Auto
    }
    fn audio(&self) -> AudioMap<'_> {
        AudioMap::none()
    }
    fn define_scenes(&self) -> Scenes<'_> {
        Scenes::from(vec![
            &self.hook as &dyn Scene,
            &self.play,
            &self.sprint,
            &self.end,
        ])
    }
    fn render_frame<'a>(&'a self, frame: Frame, ctx: &FFramesContext<'a, '_>) -> Svgr<'a> {
        let grid = ctx.get_image("grid.png");
        svgr!(<svg xmlns="http://www.w3.org/2000/svg" width="1280" height="720" viewBox="0 0 1280 720">
            <rect width="1280" height="720" fill={INK}/>
            {grid.map(|bg|svgr!(<image href={bg.href()} x={-frame.seconds()*11.} y="0" width="1571" height="720" opacity="0.72"/>))}
            {ctx.render_scenes(&frame)}
        </svg>)
    }
}

fn key(x: f32, y: f32, w: f32, txt: &'static str, pressed: bool) -> Svgr<'static> {
    let fill = if pressed { GOLD } else { "#fff8ee" };
    let shadow = if pressed { "#cc6630" } else { "#9280bf" };
    svgr!(<g transform={Transform::translate(x,y)}>
        <rect width={w} height="50" rx="11" fill={shadow}/>
        <g transform={Transform::translate(0,if pressed{6}else{0})}>
          <rect width={w} height="42" rx="11" fill={fill}/>
          <text x={w*0.5} y="30" text-anchor="middle" font-family="DM Mono" font-size="24" font-weight="500" fill={INK}>{txt}</text>
        </g>
    </g>)
}

#[derive(Debug)]
struct Hook(Clip<'static>);
impl Scene for Hook {
    fn duration(&self) -> Duration<'_> {
        self.0.duration()
    }
    fn audio(&self) -> AudioMap<'_> {
        AudioMap::from([
            AudioTrack::new("clip.mp4", Second(0.)..Second(2.4))
                .gain_db(1.0)
                .fade_out(0.17),
            AudioTrack::new("coin.wav", Second(2.21)..Second(2.39)).gain_db(-9.),
        ])
    }
    fn render_frame<'a>(&'a self, frame: Frame, ctx: &FFramesContext<'a, '_>) -> Svgr<'a> {
        let t = frame.seconds();
        let Some(img) = self.0.image(&frame, ctx) else {
            return Svgr::empty();
        };
        let pos = 300. + t * 64.;
        svgr!(<g>
          <g transform={frame.animate(timeline!(at 0.0 => 0.35, animate Transform::translate(0,-16) => Transform::translate(0,0), Easing::EaseOut,))}>
            <text x="640" y="92" text-anchor="middle" font-family={FONT} font-weight="400" font-size="78" fill="white">"Bun posted a video."</text>
          </g>
          <rect x="196" y="126" width="888" height="552" rx="22" fill="#0b0617" stroke="#9264c8" stroke-width="3"/>
          <image href={img.href()} x="208" y="138" width="864" height="475.2"/>
          <path d="M233 631h7v23h-7z M246 631h7v23h-7z" fill="white"/>
          <path d="M300 643H926" stroke="#413357" stroke-width="6" stroke-linecap="round"/>
          <path d={format!("M300 643H{pos}")} stroke={ICE} stroke-width="6" stroke-linecap="round"/>
          <circle cx={pos} cy="643" r="9" fill={ICE}/>
          <text x="1050" y="651" font-family="DM Mono" font-size="22" font-weight="500" text-anchor="end" fill="white">"0:10"</text>
          <g transform={frame.animate(timeline!(at 1.45 => 1.96, animate Transform::translate(400,180) => Transform::translate(0,0), Easing::EaseOut,))}>
            {key(917.,484.,184.,"SPACE",t>2.2)}
            <path d="M1030 514l5 55 13-14 13 24 12-7-14-23 20-3z" fill="white" stroke={INK} stroke-width="5" stroke-linejoin="round"/>
          </g>
        </g>)
    }
}

#[derive(Debug)]
struct Run {
    clip: Clip<'static>,
    first: bool,
}
impl Scene for Run {
    fn name(&self) -> &'static str {
        if self.first { "Playable" } else { "Sprint" }
    }
    fn duration(&self) -> Duration<'_> {
        self.clip.duration()
    }
    fn audio(&self) -> AudioMap<'_> {
        // The source tweet already says "let's move". Carry the game's music
        // across the handoff and bring back the live mix after that same line.
        if self.first {
            return AudioMap::from([
                AudioTrack::new("start.ogg", Second(0.)..Second(0.69))
                    .offset(0.80)
                    .gain_db(-7.0)
                    .fade_in(0.02)
                    .fade_out(0.15),
                AudioTrack::new("jump.wav", Second(0.1)..Second(0.27)).gain_db(-6.),
                AudioTrack::new(GAME, Second(0.55)..Second(self.clip.seconds() as f32))
                    .offset(1.35)
                    .gain_db(2.)
                    .fade_in(0.14)
                    .fade_out(0.08),
            ]);
        }
        AudioMap::from([
            AudioTrack::new(GAME, Second(0.)..Second(self.clip.seconds() as f32))
                .offset(self.clip.source.start as f32)
                .gain_db(2.0)
                .fade_in(0.025)
                .fade_out(0.01),
        ])
    }
    fn render_frame<'a>(&'a self, frame: Frame, ctx: &FFramesContext<'a, '_>) -> Svgr<'a> {
        let Some(img) = self.clip.image(&frame, ctx) else {
            return Svgr::empty();
        };
        let t = frame.seconds();
        let input = (self.clip.source.start * 120.).round() as usize + frame.index * 2;
        let buttons = KEYS.get(input).copied().unwrap_or(0);
        let cue = ctx
            .get_subtitles("run.vtt")
            .and_then(|s| s.active_cues(t as f64 + self.clip.source.start).next())
            .map(|(_, c)| c.phrase().to_string())
            .unwrap_or_default();
        let open = if self.first {
            OPEN.solve(&(t - 1.78).clamp(0., 0.42))
        } else {
            1.
        };
        let intro = self.first && t < 1.97;
        let w = 864. + 256. * open;
        let y = 138. - 133. * open;
        let picture = svgr!(<g>
            <rect x={(1280.-w)/2.-4.} y={y-4.} width={w+8.} height={w*0.55+8.} rx="6" fill={ICE}/>
            <image href={img.href()} x={(1280.-w)/2.} y={y} width={w} height={w*0.55}/>
        </g>);
        svgr!(<g>
            {picture}
            {intro.then(||svgr!(<g opacity={frame.animate(timeline!(at 1.68 => 1.94, animate 1.0 => 0.0, Easing::EaseOut,))} transform={frame.animate(timeline!(at 0.0, animate Transform::translate(0,21) => Transform::translate(0,0), Easing::Spring{mass:1.0,stiffness:220.0,damping:19.0},))}>
                <text x="640" y="93" font-family={FONT} font-size="78" font-weight="400" text-anchor="middle" fill={GOLD}>"I made it playable."</text>
            </g>))}
            {key(105.,645.,64.,"D",buttons&1!=0)}
            {key(180.,645.,156.,"SPACE",buttons&4!=0)}
            {(!self.first && t<1.77).then(||svgr!(<g opacity={frame.animate(timeline!(at 1.48 => 1.76, animate 1.0 => 0.0, Easing::EaseOut,))} transform={frame.animate(timeline!(at 0.0 => 0.26, animate Transform::translate(154,0) => Transform::translate(0,0), Easing::EaseOut,))}>
              <path d="M554 650h12l-14 36h-12zM575 650h12l-14 36h-12zM596 650h12l-14 36h-12z" fill={GOLD}/>
              <text x="626" y="683" font-family={FONT} font-weight="400" font-size="42" fill={GOLD}>"FINAL STRETCH"</text>
            </g>))}
            <text x="786" y="684" font-family={FONT} font-weight="400" font-size="38" fill="white" text-anchor="middle">{cue}</text>
        </g>)
    }
}

#[derive(Debug)]
struct Challenge;
impl Scene for Challenge {
    fn duration(&self) -> Duration<'_> {
        Duration::Seconds(2.5)
    }
    fn audio(&self) -> AudioMap<'_> {
        AudioMap::from([AudioTrack::new(GAME, Second(0.)..Second(2.5))
            .offset(44.28333)
            .gain_db(3.0)
            .fade_out(0.25)])
    }
    fn render_frame<'a>(&'a self, frame: Frame, _ctx: &FFramesContext<'a, '_>) -> Svgr<'a> {
        let stars=(0..26).map(|i|{
            let age=(frame.seconds()*0.52+i as f32*0.31)%1.;
            let a=i as f32*2.4;
            let x=640.+(310.+age*480.)*a.cos();
            let y=320.+(250.+age*260.)*a.sin();
            let clear=if (155.0..1125.0).contains(&x) { ((y-575.0).abs()-75.0).clamp(0.0,40.0)/40.0 }else{1.0};
            let color=[GOLD,ICE,"#ff5589"][i%3];
            svgr!(<path transform={Transform::translate(x,y)} opacity={(1.-age)*clear} d="M0-14L4-4 11 0 4 4 0 14-4 4-11 0-4-4Z" fill={color}/>)
        }).collect::<Vec<_>>();
        svgr!(<g>
          {stars}
          <g transform={frame.animate(timeline!(at 0.0, animate Transform::translate(180,40) => Transform::translate(0,0), Easing::Spring{mass:1.0,stiffness:150.0,damping:13.0},))}>
            <g transform="translate(640 141) rotate(-10)">
              <path d="M-47 35Q-97 47-73 63Q-53 68-35 47M43 41Q80 73 85 52Q85 34 53 26" fill="#ffedde" stroke="#100921" stroke-width="6"/>
              <path d="M-65 17Q-72-16-33-47L-40-66Q-15-65-7-46Q57-46 67 5Q78 64 0 64Q-59 63-65 17Z" fill="#fffaf4" stroke="#100921" stroke-width="6"/>
              <circle cx="-40" cy="-64" r="16" fill="#fffaf4" stroke="#100921" stroke-width="5"/>
              <path d="M-54-23Q-10-36 44-32L54-21Q-5-22-63-9Z" fill="#55dcfa"/>
              <g fill={INK}><ellipse cx="-12" cy="4" rx="6" ry="9"/><ellipse cx="33" cy="4" rx="6" ry="9"/></g>
              <path d="M2 19Q11 35 22 19" fill="none" stroke={INK} stroke-width="5" stroke-linecap="round"/>
              <g fill="#ff9eb4"><ellipse cx="-30" cy="17" rx="11" ry="6"/><ellipse cx="47" cy="17" rx="11" ry="6"/></g>
            </g>
          </g>
          <text x="640" y="307" font-family={FONT} font-size="86" font-weight="400" text-anchor="middle" fill="white">"Can you beat"</text>
          <g transform={frame.animate(timeline!(at 0.15, animate Transform::translate(0,46) => Transform::translate(0,0), Easing::Spring{mass:1.0,stiffness:210.0,damping:17.0},))}>
            <text x="640" y="455" text-anchor="middle" font-family={FONT} font-weight="400" font-size="160" fill={GOLD}>"44.33s?"</text>
          </g>
          <g opacity={frame.animate(timeline!(at 0.06 => 0.25, animate 0.0 => 1.0, Easing::EaseOut,))}>
            <text x="640" y="555" font-family={FONT} font-size="40" font-weight="400" text-anchor="middle" fill={ICE}>"PLAY BUN RUN FREE"</text>
            <text x="640" y="621" font-family="DM Mono" font-size="43" font-weight="500" text-anchor="middle" fill="white">"https://nestwing0.itch.io/bun-run"</text>
          </g>
        </g>)
    }
}
