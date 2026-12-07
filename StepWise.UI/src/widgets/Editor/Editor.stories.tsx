import { createStoryRouter } from '@/stories/StoryRouter'
import type { Meta, StoryObj } from '@storybook/react'
import { Editor } from '.'
import { useLayoutEffect } from 'react'
import { RootContext, WorkspaceContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { StoryClient } from '@/stories/StoryClient'
import { UserPreference } from '@/stores/Theme'


const router = createStoryRouter()

const rootStore = new RootStore(StoryClient, router)
rootStore.orgCtx.orgId = 1
StoryClient.xSwOrgId = 1
rootStore.workspaceCtx.setMode(WorkspaceMode.Write)

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Editor',
    component: Editor,
    tags: ['autodocs'],
    parameters: {
        layout: 'fullscreen'
    },
    decorators: [
        (Story, context) => {
            useLayoutEffect(() => {
                rootStore.theme.setUserPreference(context.globals.theme === 'dark' ? UserPreference.dark : UserPreference.light)
            }, [context.globals.theme])

            return (
      <RootContext.Provider value={rootStore}>
      <WorkspaceContext.Provider value={rootStore.workspaceCtx}>
        <Story/>
      </WorkspaceContext.Provider>
      </RootContext.Provider>
            )
        },
        (Story) => {

            useLayoutEffect(() => {
                const style = document.body.style
                style.overflow = 'hidden'
                style.height = '100vh'
                style.width = '100vw'
            }, [])

            return <div className="h-screen w-screen overflow-hidden"><Story/></div>
        }
    ]
} satisfies Meta<typeof Editor>

export default meta
type Story = StoryObj<typeof meta>

const storyDocument = {
    id: '00000000-0000-0000-0000-000000000001',
    version: 0,
    orgId: 1,
}

export const Default: Story = {
    args: {
        doc: {...storyDocument, content: '<b>Foo</b>'},
        collaborative: false,
    },

    decorators: [
        (Story) => (
        <div style={{height: '100vh', minHeight: '100px', overflow: 'hidden'}} >
            <Story/>
        </div>)
    ],
}

export const CodeHighlighting: Story = {
    args: {
        ...Default.args,
        doc: {
            ...storyDocument,
            content: `
                <h1>Code highlighting</h1>
                <p>Change languages, edit source, and switch the Storybook theme.</p>
                <h2>C#</h2>
                <pre><code class="language-csharp">public record Checklist(string Name, bool Complete);

List&lt;Checklist&gt; tasks = [new("Review the runbook", false)];</code></pre>
                <h2>TypeScript alias</h2>
                <pre><code class="language-ts">type Checklist = { name: string; complete: boolean }

const task: Checklist = { name: 'Review the runbook', complete: false }</code></pre>
                <h2>JSON</h2>
                <pre><code class="language-json">{
  "name": "Review the runbook",
  "complete": false
}</code></pre>
                <h2>Plain text</h2>
                <pre><code>Source without a language stays plain text.
Whitespace and &lt;literal tags&gt; stay editable.</code></pre>
                <h2>Unknown imported language</h2>
                <pre><code class="language-stepwise-custom">task "Review the runbook" {
  complete = false
}</code></pre>
            `,
        },
    },
}

export const Mermaid: Story = {
    args: {
        ...Default.args,
        doc: {
            ...storyDocument,
            content: `
                <h1>Mermaid diagrams</h1>
                <p>Preview each diagram, return to Code to edit, and try both themes.</p>
                <h2>Review workflow</h2>
                <pre><code class="language-mermaid">flowchart TD
    Draft[Draft runbook] --&gt; Review{Approved?}
    Review --&gt;|Yes| Publish[Publish runbook]
    Review --&gt;|No| Draft</code></pre>
                <h2>Collaboration sequence</h2>
                <pre><code class="language-mermaid">sequenceDiagram
    participant Alice
    participant Server
    participant Bob
    Alice-&gt;&gt;Server: Submit document edit
    Server-&gt;&gt;Bob: Broadcast document edit
    Bob-&gt;&gt;Bob: Update local document</code></pre>
                <h2>TLS 1.3 handshake</h2>
                <p>Simplified full handshake with server authentication, without 0-RTT or client authentication.</p>
                <pre><code class="language-mermaid">sequenceDiagram
    participant Client
    participant Server
    Client-&gt;&gt;Server: ClientHello (supported versions, key share)
    Server-&gt;&gt;Client: ServerHello (TLS 1.3, selected key share)
    Note over Client,Server: Derive handshake traffic keys from shared secret
    rect rgba(128, 128, 128, 0.12)
        Note over Client,Server: Encrypted with handshake traffic keys
        Server-&gt;&gt;Client: EncryptedExtensions
        Server-&gt;&gt;Client: Certificate (server chain)
        Server-&gt;&gt;Client: CertificateVerify (transcript signature)
        Server-&gt;&gt;Client: Finished (transcript authentication)
        Client-&gt;&gt;Client: Validate certificate chain and hostname
        alt Certificate validation fails
            Client-&gt;&gt;Server: Fatal alert and abort connection
        else Certificate is trusted
            Client-&gt;&gt;Client: Verify CertificateVerify and server Finished
            Note over Client,Server: Continue only if both verifications succeed
            Client-&gt;&gt;Server: Finished
            Server-&gt;&gt;Server: Verify client Finished
        end
    end
    opt Handshake completed successfully
        Note over Client,Server: Use application traffic keys
        Client-&gt;&gt;Server: Encrypted application data (request)
        Server-&gt;&gt;Client: Encrypted application data (response)
    end</code></pre>
                <h2>Canary deployment</h2>
                <pre><code class="language-mermaid">flowchart TD
    subgraph Build[Build and verification]
        Commit[Push release commit] --&gt; Test{Tests pass?}
        Test --&gt;|Yes| Image[Publish immutable image]
        Test --&gt;|No| Stop[Stop release]
    end
    subgraph Staging[Staging environment]
        Image --&gt; DeployStage[Deploy image to staging]
        DeployStage --&gt; StageHealth{Smoke tests and health checks pass?}
        StageHealth --&gt;|No| Stop
    end
    subgraph Production[Production rollout]
        StageHealth --&gt;|Yes| Canary[Route 5% of traffic to canary]
        Canary --&gt; Observe[Observe error rate and latency]
        Observe --&gt; CanaryHealth{Within health thresholds?}
        CanaryHealth --&gt;|Yes| Promote[Promote canary to 100%]
        Promote --&gt; FleetHealth{Full rollout healthy?}
        FleetHealth --&gt;|Yes| Complete[Mark release complete]
        CanaryHealth --&gt;|No| Rollback[Restore previous stable version]
        FleetHealth --&gt;|No| Rollback
        Rollback --&gt; Recovery{Service health restored?}
        Recovery --&gt;|Yes| Investigate[Pause rollout and investigate]
        Recovery --&gt;|No| Incident[Escalate incident]
    end</code></pre>
                <p>Text after the diagrams remains reachable for normal editing.</p>
            `,
        },
    },
}

export const InvalidMermaid: Story = {
    args: {
        ...Default.args,
        doc: {
            ...storyDocument,
            content: `
                <h1>Mermaid error recovery</h1>
                <p>Open Preview to see the error, then return to Code and close the missing bracket.</p>
                <pre><code class="language-mermaid">flowchart TD
    Draft[Draft runbook] --&gt; Publish[Publish runbook</code></pre>
                <p>A failed preview must leave this source and surrounding text editable.</p>
            `,
        },
    },
}
