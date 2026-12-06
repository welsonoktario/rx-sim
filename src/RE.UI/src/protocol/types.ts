export type ProtocolChapter = {
  index: number
  name: string
  offsetMs: number
  firstStepIndex: number
}

export type ProtocolStepSummary = {
  index: number
  offsetMs: number
  task: string
  summary: string
}

export type ProtocolScriptInfo = {
  name: string
  labware: string
  durationMs: number
  chapters: ProtocolChapter[]
  steps: ProtocolStepSummary[]
}
