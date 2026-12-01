import QC from 'qrcode'
import { useEffect, useRef, useState } from 'react'

export interface QRCodeProps {
    value: string
}


export const SwQRCode = ({value}: QRCodeProps) => {
    const ref = useRef<HTMLDivElement>(null)

    const [dataUrl, setDataUrl] = useState<string>()
    const [svgString, setSvgString] = useState<string>()

    useEffect(() => {
        QC.toDataURL(value).then(setDataUrl)
        QC.toString(value, {type: 'svg'}).then(svgString => {
            setSvgString(svgString)
            console.log(svgString)
            const parser = new DOMParser()
        })
    }, [])

    return (
        <div className='w-full h-full' dangerouslySetInnerHTML={{__html: svgString!}}/>
    )
}