function lcs(words) {
    let first = words[0] || ''

    for (let len = first.length; len > 0; len--) {

        for (let start = 0; start + len <= first.length; start++) {

            const substring = first.slice(start, start + len)
            
            let found = true

            for (let word of words) {
                if (!word.includes(substring)) {
                    found = false
                    break
                }
            }
            if (found) {
                return substring
            }
        }
    }

    return ""
}

console.log(lcs(process.argv.slice(2)))