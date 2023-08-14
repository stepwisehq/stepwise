
export interface AvatarProps {
    src?: string
    alt?: string
}

export const Avatar = (props: AvatarProps) => {
    const {
        src = "data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIGNsYXNzPSJpY29uIGljb24tdGFibGVyIGljb24tdGFibGVyLXVzZXItY2lyY2xlIiB3aWR0aD0iMjQiIGhlaWdodD0iMjQiIHZpZXdCb3g9IjAgMCAyNCAyNCIgc3Ryb2tlLXdpZHRoPSIyIiBzdHJva2U9ImN1cnJlbnRDb2xvciIgZmlsbD0ibm9uZSIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIj4KICAgPHBhdGggc3Ryb2tlPSJub25lIiBkPSJNMCAwaDI0djI0SDB6IiBmaWxsPSJub25lIj48L3BhdGg+CiAgIDxwYXRoIGQ9Ik0xMiAxMm0tOSAwYTkgOSAwIDEgMCAxOCAwYTkgOSAwIDEgMCAtMTggMCI+PC9wYXRoPgogICA8cGF0aCBkPSJNMTIgMTBtLTMgMGEzIDMgMCAxIDAgNiAwYTMgMyAwIDEgMCAtNiAwIj48L3BhdGg+CiAgIDxwYXRoIGQ9Ik02LjE2OCAxOC44NDlhNCA0IDAgMCAxIDMuODMyIC0yLjg0OWg0YTQgNCAwIDAgMSAzLjgzNCAyLjg1NSI+PC9wYXRoPgo8L3N2Zz4=",
        alt = ""
    } = props

    console.log("avatar", props)

    return (
        <img
            className="rounded-full"
            src={src}
            alt={alt}
        />
    )
}
