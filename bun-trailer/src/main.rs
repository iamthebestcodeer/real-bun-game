use fframes::cli::clap;
use fframes::{EncoderOptions, MediaDirectory, RenderOptions, cli};
#[cfg(feature = "dynamic-linking")]
use fframes_dylib as _;
use std::process::ExitCode;

#[derive(Debug, clap::Args)]
struct Options {}

fn main() -> ExitCode {
    let args = cli::parse::<Options>();
    let dir = MediaDirectory::read_folder("media").expect("media directory");
    let media = dir.process_media_source().expect("decode media");
    let reel = bun_trailer::Trailer::new();
    cli::new(
        &reel,
        RenderOptions {
            media: Some(&media),
            video_encoder_options: EncoderOptions {
                preferred_encoder: Some("libx264"),
                codec_params: Some(&[("crf", "16"), ("preset", "fast"), ("tune", "animation")]),
                ..Default::default()
            },
            ..Default::default()
        },
    )
    .args(args)
    .run()
}
