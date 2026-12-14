// process.argv = [path to node, path to this script, ... our arguments ]
// slice(2) = new array that skips the first two, so only our arguments remain
// no arguments -> [] (an empty array)

const words = process.argv.slice(2)
// console.log(words)

const first = words[0]

// declare a function that takes an array of strings
function lcs(words) {

    // get the first word, or an empty string if no words provided
    const first = words[0] || ''

    // start with the longest possible substring length
    // decrease the length by 1 after each iteration
    for (let len = first.length; len > 0; len--) {

        // start at index 0 and move on position to the right
        // continue as long as the entire substring fits inside the first word
        for (let start = 0; start + len <= first.length; start++) {
            
            // extract a substring of length 'len' starting at index 'start'
            // slice includes the starting index but exaludes the ending index
            const piece = first.slice(start, start + len)

            // initially, assume that all words contain this substring
            let found = true
            
            // iterate through every word in the array
            for (let word of words) {

                // check if the current word does NOT contain the substring
                if (!word.includes(piece)) {

                    // the substring is not common to all words
                    found = false
                    
                    // stop checking the remainign words
                    break
                }
            }

            // if every word contains teh substring, found is still true
            if (found) {

                // return the substring and terminate the entire function
                // it is a longest common substring becaseu we check
                // longer substrings before shorter ones
                return piece
            }
        }
    }
    // no common substring was found
    return ''
}


// get command-line arguments, exlcuding the node.js
// executable path and the script path
// pass the resulting array to lcs() and print the result
console.log(lcs(process.argv.slice(2)))